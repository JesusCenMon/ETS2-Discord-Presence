using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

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
    private readonly ConcurrentDictionary<Guid, StreamWriter> sseClients = new();
    private readonly Func<string> getStateJson;
    private readonly Func<string, string, string, Task<HttpResponseData>> handleRequest;
    private readonly string indexHtml;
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
        indexHtml = Encoding.UTF8.GetString(indexRaw ?? ReadEmbedded("ets2.ui.index.html"))
            .Replace("__ETS2_TOKEN__", token, StringComparison.Ordinal);
        stylesBytes = stylesRaw ?? ReadEmbedded("ets2.ui.styles.css");
        appJsBytes = appJsRaw ?? ReadEmbedded("ets2.ui.app.js");

        listener = new TcpListener(IPAddress.Loopback, 0) { ExclusiveAddressUse = true };
        listener.Start(32);
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;
        _ = Task.Run(() => AcceptLoopAsync(stop.Token));
        _ = Task.Run(() => KeepaliveLoopAsync(stop.Token));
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
        var payload = $"data: {getStateJson()}\n\n";
        foreach (var (id, writer) in sseClients)
        {
            try
            {
                lock (writer)
                {
                    writer.Write(payload);
                    writer.Flush();
                }
            }
            catch
            {
                if (sseClients.TryRemove(id, out var removed))
                    try { removed.Dispose(); } catch { }
            }
        }
    }

    private async Task KeepaliveLoopAsync(CancellationToken cancellation)
    {
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                await Task.Delay(15_000, cancellation).ConfigureAwait(false);
                foreach (var (id, writer) in sseClients)
                {
                    try
                    {
                        lock (writer)
                        {
                            writer.Write(": ping\n\n");
                            writer.Flush();
                        }
                    }
                    catch
                    {
                        if (sseClients.TryRemove(id, out var removed))
                            try { removed.Dispose(); } catch { }
                    }
                }
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task AcceptLoopAsync(CancellationToken cancellation)
    {
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(cancellation).ConfigureAwait(false);
                _ = Task.Run(() => HandleClientAsync(client, cancellation), cancellation);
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
            var (method, rawTarget, headers, body) = await ReadHttpRequestAsync(stream, cancellation).ConfigureAwait(false);
            if (method is null || rawTarget is null) return;

            var qIndex = rawTarget.IndexOf('?');
            var path = qIndex >= 0 ? rawTarget[..qIndex] : rawTarget;
            var query = qIndex >= 0 ? rawTarget[(qIndex + 1)..] : "";

            if (method == "GET" && (path == "/" || path == "/index.html"))
            {
                await WriteResponseAsync(stream, new(200, "text/html; charset=utf-8",
                    Encoding.UTF8.GetBytes(indexHtml),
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
                await ServeSseAsync(client, stream, cancellation).ConfigureAwait(false);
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
    }

    private async Task ServeSseAsync(TcpClient client, NetworkStream stream, CancellationToken cancellation)
    {
        var head = "HTTP/1.1 200 OK\r\n"
            + "Content-Type: text/event-stream; charset=utf-8\r\n"
            + "Cache-Control: no-cache\r\n"
            + "Connection: keep-alive\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), cancellation).ConfigureAwait(false);
        var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
        var id = Guid.NewGuid();
        sseClients[id] = writer;
        try
        {
            var initial = $"data: {getStateJson()}\n\n";
            lock (writer)
            {
                writer.Write(initial);
                writer.Flush();
            }
            var probe = new byte[1];
            while (!cancellation.IsCancellationRequested && client.Connected)
            {
                var readTask = stream.ReadAsync(probe, cancellation).AsTask();
                var delayTask = Task.Delay(30_000, cancellation);
                var finished = await Task.WhenAny(readTask, delayTask).ConfigureAwait(false);
                if (finished == readTask)
                {
                    if (await readTask.ConfigureAwait(false) == 0) break;
                }
            }
        }
        finally
        {
            if (sseClients.TryRemove(id, out var removed))
                try { removed.Dispose(); } catch { }
        }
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
        var contentLength = 0;
        for (var i = 1; i < lines.Length; i++)
        {
            var colon = lines[i].IndexOf(':');
            if (colon <= 0) continue;
            var name = lines[i][..colon].Trim().ToLowerInvariant();
            var value = lines[i][(colon + 1)..].Trim();
            headers[name] = value;
            if (name == "content-length" && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var len))
                contentLength = Math.Clamp(len, 0, 2 * 1024 * 1024);
        }

        if (contentLength == 0) return (method, target, headers, "");
        var bodyOffset = headerEnd + 4;
        var bodyBytes = new byte[contentLength];
        var already = Math.Min(contentLength, filled - bodyOffset);
        if (already > 0) Array.Copy(buffer, bodyOffset, bodyBytes, 0, already);
        while (already < contentLength)
        {
            var read = await stream.ReadAsync(bodyBytes.AsMemory(already, contentLength - already), cancellation).ConfigureAwait(false);
            if (read == 0) break;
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
        await stream.WriteAsync(headBytes, cancellation).ConfigureAwait(false);
        if (resp.Body.Length > 0)
            await stream.WriteAsync(resp.Body, cancellation).ConfigureAwait(false);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        stop.Cancel();
        foreach (var (_, writer) in sseClients)
            try { writer.Dispose(); } catch { }
        sseClients.Clear();
        try { listener.Stop(); } catch { }
        stop.Dispose();
    }
}
