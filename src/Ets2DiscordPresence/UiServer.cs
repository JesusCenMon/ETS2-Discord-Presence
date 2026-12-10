using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

namespace Ets2DiscordPresence;

internal sealed class UiServer : IDisposable
{
    internal sealed record HttpResponseData(int StatusCode, string ContentType, byte[] Body,
        IReadOnlyDictionary<string, string>? Headers = null);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly TcpListener listener;
    private readonly string token;
    private readonly CancellationTokenSource stop = new();
    private const int MaxBodyBytes = 2 * 1024 * 1024;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan WriteTimeout = TimeSpan.FromSeconds(5);
    private static readonly byte[] Ping = ": ping\n\n"u8.ToArray();
    private readonly ConcurrentDictionary<Guid, Channel<byte[]>> sseClients = new();
    private readonly SemaphoreSlim connections = new(64, 64);
    private readonly object broadcastLock = new();
    private string? lastBroadcastState;
    private readonly Func<string> getStateJson;
    private readonly Func<string, string, string, Task<HttpResponseData>> handleRequest;
    private readonly byte[] indexHtml;
    private readonly byte[] stylesBytes;
    private readonly byte[] appJsBytes;
    private volatile bool disposed;

    public int Port { get; }
    public string Url => $"http://127.0.0.1:{Port}/";
    public string Token => token;

    public UiServer(
        Func<string> getStateJson,
        Func<string, string, string, Task<HttpResponseData>> handleRequest,
        byte[]? indexRaw = null,
        byte[]? stylesRaw = null,
        byte[]? appJsRaw = null)
    {
        this.getStateJson = getStateJson;
        this.handleRequest = handleRequest;
        token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        indexHtml = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(indexRaw ?? ReadEmbedded("ets2.ui.index.html"))
            .Replace("__ETS2_TOKEN__", token, StringComparison.Ordinal));
        stylesBytes = stylesRaw ?? ReadEmbedded("ets2.ui.styles.css");
        appJsBytes = appJsRaw ?? ReadEmbedded("ets2.ui.app.js");

        listener = new TcpListener(IPAddress.Loopback, 0) { ExclusiveAddressUse = true };
        listener.Start(32);
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        _ = AcceptLoopAsync(stop.Token);
    }

    private static byte[] ReadEmbedded(string name)
    {
        using var stream = AppResources.Open(name);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    public static string SerializeJson(object value) => JsonSerializer.Serialize(value, JsonOptions);

    public static HttpResponseData Json(int code, object value) =>
        new(code, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(SerializeJson(value)),
            new Dictionary<string, string> { ["Cache-Control"] = "no-store" });

    public void BroadcastState()
    {
        if (disposed || sseClients.IsEmpty) return;
        lock (broadcastLock)
        {
            var state = getStateJson();
            if (string.Equals(state, lastBroadcastState, StringComparison.Ordinal)) return;
            lastBroadcastState = state;
            var payload = EncodeEvent(state);
            foreach (var channel in sseClients.Values)
                if (channel.Writer.TryWrite(payload)) EngineMetrics.StateBytes.Add(payload.Length);
        }
    }

    private static byte[] EncodeEvent(string state) => Encoding.UTF8.GetBytes($"data: {state}\n\n");

    private async Task AcceptLoopAsync(CancellationToken cancellation)
    {
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(cancellation).ConfigureAwait(false);
                if (connections.Wait(0))
                    _ = Task.Run(() => HandleClientAsync(client, cancellation));
                else
                    client.Dispose();
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException) { }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken cancellation)
    {
        try
        {
            using var _ = client;
            using var stream = client.GetStream();
            (string? method, string? rawTarget, Dictionary<string, string> headers, string body) request;
            using (var readTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            {
                readTimeout.CancelAfter(RequestTimeout);
                try { request = await ReadHttpRequestAsync(stream, readTimeout.Token).ConfigureAwait(false); }
                catch (InvalidDataException)
                {
                    await WriteResponseAsync(stream, new(400, "text/plain; charset=utf-8", "invalid request"u8.ToArray()),
                        cancellation).ConfigureAwait(false);
                    return;
                }
            }
            var (method, rawTarget, headers, body) = request;
            if (method is null || rawTarget is null) return;

            var qIndex = rawTarget.IndexOf('?');
            var path = qIndex >= 0 ? rawTarget[..qIndex] : rawTarget;
            var query = qIndex >= 0 ? rawTarget[(qIndex + 1)..] : "";

            if (method == "GET" && (path == "/" || path == "/index.html"))
            {
                await WriteResponseAsync(stream, new(200, "text/html; charset=utf-8",
                    indexHtml,
                    new Dictionary<string, string> { ["Cache-Control"] = "no-store" }), cancellation).ConfigureAwait(false);
                return;
            }
            if (method == "GET" && path == "/styles.css")
            {
                await WriteResponseAsync(stream, new(200, "text/css; charset=utf-8", stylesBytes,
                    new Dictionary<string, string> { ["Cache-Control"] = "no-store" }), cancellation).ConfigureAwait(false);
                return;
            }
            if (method == "GET" && path == "/app.js")
            {
                await WriteResponseAsync(stream, new(200, "application/javascript; charset=utf-8", appJsBytes,
                    new Dictionary<string, string> { ["Cache-Control"] = "no-store" }), cancellation).ConfigureAwait(false);
                return;
            }

            if (!IsAuthorized(headers, query))
            {
                await WriteResponseAsync(stream, new(401, "text/plain; charset=utf-8", "unauthorized"u8.ToArray()),
                    cancellation).ConfigureAwait(false);
                return;
            }

            if (method == "GET" && path == "/api/events")
            {
                await ServeSseAsync(stream, cancellation).ConfigureAwait(false);
                return;
            }

            if (method == "GET" && path == "/api/state")
            {
                await WriteResponseAsync(stream, new(200, "application/json; charset=utf-8",
                    Encoding.UTF8.GetBytes(getStateJson()),
                    new Dictionary<string, string> { ["Cache-Control"] = "no-store" }), cancellation).ConfigureAwait(false);
                return;
            }

            var response = await handleRequest(method, rawTarget, body).ConfigureAwait(false);
            await WriteResponseAsync(stream, response, cancellation).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException) { }
        finally { connections.Release(); }
    }

    private async Task ServeSseAsync(NetworkStream stream, CancellationToken cancellation)
    {
        var head = "HTTP/1.1 200 OK\r\n"
            + "Content-Type: text/event-stream; charset=utf-8\r\n"
            + "Cache-Control: no-cache\r\n"
            + "Connection: keep-alive\r\n\r\n";
        await WriteWithTimeoutAsync(stream, Encoding.ASCII.GetBytes(head), cancellation).ConfigureAwait(false);
        var channel = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(1)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.DropOldest
        });
        var id = Guid.NewGuid();
        lock (broadcastLock)
        {
            channel.Writer.TryWrite(EncodeEvent(getStateJson()));
            sseClients[id] = channel;
            lastBroadcastState = null;
        }

        using var connection = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var disconnected = ObserveDisconnectAsync(stream, connection);
        EngineMetrics.ActiveEventStreams.Add(1);
        try
        {
            while (!connection.IsCancellationRequested)
            {
                byte[] payload;
                using (var nextEvent = CancellationTokenSource.CreateLinkedTokenSource(connection.Token))
                {
                    nextEvent.CancelAfter(TimeSpan.FromSeconds(15));
                    try { payload = await channel.Reader.ReadAsync(nextEvent.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (!connection.IsCancellationRequested) { payload = Ping; }
                    catch (ChannelClosedException) { break; }
                }
                await WriteWithTimeoutAsync(stream, payload, connection.Token).ConfigureAwait(false);
            }
        }
        finally
        {
            EngineMetrics.ActiveEventStreams.Add(-1);
            sseClients.TryRemove(id, out _);
            channel.Writer.TryComplete();
            connection.Cancel();
            await disconnected.ConfigureAwait(false);
        }
    }

    private static async Task ObserveDisconnectAsync(NetworkStream stream, CancellationTokenSource connection)
    {
        try { await stream.ReadAsync(new byte[1], connection.Token).ConfigureAwait(false); }
        catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException) { }
        finally { connection.Cancel(); }
    }

    private static async Task WriteWithTimeoutAsync(NetworkStream stream, byte[] data, CancellationToken cancellation)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(WriteTimeout);
        await stream.WriteAsync(data, deadline.Token).ConfigureAwait(false);
    }

    internal bool IsAuthorized(IReadOnlyDictionary<string, string> headers, string query)
    {
        if (headers.TryGetValue("x-ets2-token", out var hdr) && CryptographicEquals(hdr, token))
            return true;
        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = part.IndexOf('=');
            if (eq > 0 && part[..eq] == "token")
            {
                var val = Uri.UnescapeDataString(part[(eq + 1)..]);
                if (CryptographicEquals(val, token)) return true;
            }
        }
        return false;
    }

    private static bool CryptographicEquals(string a, string b)
    {
        var ba = Encoding.UTF8.GetBytes(a);
        var bb = Encoding.UTF8.GetBytes(b);
        return ba.Length == bb.Length && CryptographicOperations.FixedTimeEquals(ba, bb);
    }

    private static async Task<(string? Method, string? Target, Dictionary<string, string> Headers, string Body)> ReadHttpRequestAsync(
        NetworkStream stream, CancellationToken cancellation)
    {
        var buffer = new byte[16_384];
        var filled = 0;
        var headerEnd = -1;
        while (filled < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(filled), cancellation).ConfigureAwait(false);
            if (read == 0) return (null, null, [], "");
            filled += read;
            headerEnd = IndexOfHeaderEnd(buffer.AsSpan(0, filled));
            if (headerEnd >= 0) break;
        }
        if (headerEnd < 0) return (null, null, [], "");

        var headerText = Encoding.ASCII.GetString(buffer, 0, headerEnd);
        var lines = headerText.Split("\r\n");
        if (lines.Length == 0) return (null, null, [], "");
        var parts = lines[0].Split(' ');
        if (parts.Length < 2) return (null, null, [], "");
        var method = parts[0].ToUpperInvariant();
        var target = parts[1];

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int? declaredLength = null;
        for (var i = 1; i < lines.Length; i++)
        {
            var colon = lines[i].IndexOf(':');
            if (colon <= 0) continue;
            var name = lines[i][..colon].Trim().ToLowerInvariant();
            var value = lines[i][(colon + 1)..].Trim();
            headers[name] = value;
            if (name == "transfer-encoding")
                throw new InvalidDataException("Unsupported transfer encoding");
            if (name != "content-length") continue;
            if (declaredLength.HasValue ||
                !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var length) ||
                length > MaxBodyBytes)
                throw new InvalidDataException("Invalid content length");
            declaredLength = length;
        }

        var contentLength = declaredLength ?? 0;
        if (contentLength == 0) return (method, target, headers, "");
        var bodyOffset = headerEnd + 4;
        var bodyBytes = new byte[contentLength];
        var already = Math.Min(contentLength, filled - bodyOffset);
        if (already > 0) Array.Copy(buffer, bodyOffset, bodyBytes, 0, already);
        while (already < contentLength)
        {
            var read = await stream.ReadAsync(bodyBytes.AsMemory(already, contentLength - already), cancellation).ConfigureAwait(false);
            if (read == 0) throw new InvalidDataException("Incomplete request body");
            already += read;
        }
        return (method, target, headers, Encoding.UTF8.GetString(bodyBytes, 0, already));
    }

    private static int IndexOfHeaderEnd(ReadOnlySpan<byte> span)
    {
        for (var i = 0; i <= span.Length - 4; i++)
        {
            if (span[i] == '\r' && span[i + 1] == '\n' && span[i + 2] == '\r' && span[i + 3] == '\n')
                return i;
        }
        return -1;
    }

    private static async Task WriteResponseAsync(NetworkStream stream, HttpResponseData resp, CancellationToken cancellation)
    {
        var statusText = resp.StatusCode switch
        {
            200 => "200 OK",
            400 => "400 Bad Request",
            401 => "401 Unauthorized",
            403 => "403 Forbidden",
            409 => "409 Conflict",
            502 => "502 Bad Gateway",
            404 => "404 Not Found",
            405 => "405 Method Not Allowed",
            _ => "500 Internal Server Error"
        };
        var sb = new StringBuilder();
        sb.Append($"HTTP/1.1 {statusText}\r\n");
        sb.Append($"Content-Type: {resp.ContentType}\r\n");
        sb.Append($"Content-Length: {resp.Body.Length}\r\n");
        sb.Append("Connection: close\r\n");
        sb.Append("X-Content-Type-Options: nosniff\r\n");
        if (resp.Headers is not null)
        {
            foreach (var (k, v) in resp.Headers)
                sb.Append($"{k}: {v}\r\n");
        }
        sb.Append("\r\n");
        var headBytes = Encoding.ASCII.GetBytes(sb.ToString());
        await WriteWithTimeoutAsync(stream, headBytes, cancellation).ConfigureAwait(false);
        if (resp.Body.Length > 0)
            await WriteWithTimeoutAsync(stream, resp.Body, cancellation).ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        stop.Cancel();
        foreach (var channel in sseClients.Values) channel.Writer.TryComplete();
        sseClients.Clear();
        try { listener.Stop(); } catch { }
        stop.Dispose();
    }
}
