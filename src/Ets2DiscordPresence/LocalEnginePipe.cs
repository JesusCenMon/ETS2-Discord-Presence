using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text.Json;

namespace Ets2DiscordPresence;

internal static class LocalEnginePipe
{
    internal const string StatusPipe = "ETS2DiscordPresence.Status.v1";
    private const string ControlPipe = "ETS2DiscordPresence.Control.v1";
    private const int MaxMessageBytes = 8192;

    internal sealed record Request(string Action, int Seconds = 0, string? Marker = null);
    internal sealed record Response(bool Ok, string? Error = null, object? Data = null);

    public static Task ServeAsync(Func<Request, CancellationToken, Task<Response>> dispatch, CancellationToken cancellation,
        string statusPipe = StatusPipe, string controlPipe = ControlPipe) =>
        Task.WhenAll(ServePipeAsync(controlPipe, dispatch, cancellation),
            ServePipeAsync(statusPipe, (request, token) => request.Action == "status"
                ? dispatch(request, token) : Task.FromResult(new Response(false, "read-only")), cancellation));

    private static async Task ServePipeAsync(string name, Func<Request, CancellationToken, Task<Response>> dispatch, CancellationToken cancellation)
    {
        while (!cancellation.IsCancellationRequested)
        {
            // The client can still be reading the previous reply when the next listener opens.
            using var pipe = new NamedPipeServerStream(name, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            try
            {
                await pipe.WaitForConnectionAsync(cancellation);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                var request = await Read<Request>(pipe, timeout.Token);
                Response response;
                try { response = await dispatch(request, timeout.Token).WaitAsync(timeout.Token); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
                {
                    response = new(false, "operation-failed");
                }
                await Write(pipe, response, timeout.Token);
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or JsonException or InvalidDataException) { }
        }
    }

    public static async Task<Response> SendAsync(Request request, string? endpoint = null)
    {
        endpoint ??= request.Action == "status" ? StatusPipe : ControlPipe;
        using var pipe = new NamedPipeClientStream(".", endpoint, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await pipe.ConnectAsync(timeout.Token);
        await Write(pipe, request, timeout.Token);
        return await Read<Response>(pipe, timeout.Token);
    }

    private static async Task<T> Read<T>(Stream pipe, CancellationToken cancellation) where T : class
    {
        var size = new byte[4];
        await pipe.ReadExactlyAsync(size, cancellation);
        var length = BinaryPrimitives.ReadInt32LittleEndian(size);
        if (length is <= 0 or > MaxMessageBytes) throw new InvalidDataException("Invalid message length.");
        var payload = new byte[length];
        await pipe.ReadExactlyAsync(payload, cancellation);
        return JsonSerializer.Deserialize<T>(payload) ?? throw new InvalidDataException("Invalid message.");
    }

    private static async Task Write<T>(Stream pipe, T data, CancellationToken cancellation)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(data);
        if (payload.Length > MaxMessageBytes) throw new InvalidDataException("Message exceeds size limit.");
        var size = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(size, payload.Length);
        await pipe.WriteAsync(size, cancellation);
        await pipe.WriteAsync(payload, cancellation);
    }
}
