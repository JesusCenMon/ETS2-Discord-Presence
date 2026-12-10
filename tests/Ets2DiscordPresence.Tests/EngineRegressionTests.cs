using System.IO.Compression;
using System.Net.Sockets;
using System.Text;
using Xunit;

namespace Ets2DiscordPresence.Tests;

public sealed class EngineRegressionTests
{
    [Fact]
    public async Task SlowEventClientDoesNotBlockThePublisher()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var state = """{"revision":0}""";
        using var server = new UiServer(() => Volatile.Read(ref state),
            (_, _, _) => Task.FromResult(UiServer.Json(404, new { })));
        using var slow = new TcpClient { ReceiveBufferSize = 1024 };
        using var fast = new TcpClient();
        await slow.ConnectAsync("127.0.0.1", server.Port, deadline.Token);
        await fast.ConnectAsync("127.0.0.1", server.Port, deadline.Token);
        var request = Encoding.ASCII.GetBytes(
            $"GET /api/events?token={server.Token} HTTP/1.1\r\nHost: 127.0.0.1:{server.Port}\r\n\r\n");

        using var slowReader = new StreamReader(slow.GetStream());
        using var fastReader = new StreamReader(fast.GetStream());
        await slow.GetStream().WriteAsync(request, deadline.Token);
        await fast.GetStream().WriteAsync(request, deadline.Token);
        await ReadHeaders(slowReader, deadline.Token);
        await ReadHeaders(fastReader, deadline.Token);
        Assert.Equal("data: " + state, await slowReader.ReadLineAsync(deadline.Token));
        Assert.Equal("data: " + state, await fastReader.ReadLineAsync(deadline.Token));

        // Do not consume more data from the slow stream. The burst exceeds its socket buffer.
        var padding = new string('x', 2 * 1024 * 1024);
        await Task.Run(() =>
        {
            for (var revision = 1; revision <= 5; revision++)
            {
                Volatile.Write(ref state, $$"""{"revision":{{revision}},"padding":"{{padding}}"}""");
                server.BroadcastState();
            }
            Volatile.Write(ref state, """{"revision":6}""");
            server.BroadcastState();
        }, deadline.Token).WaitAsync(deadline.Token);

        string? line;
        do { line = await fastReader.ReadLineAsync(deadline.Token); }
        while (line is not null && line != """data: {"revision":6}""");
        Assert.NotNull(line);
    }

    [Fact]
    public async Task RejectsOversizedRequestBeforeReadingItsBody()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var called = false;
        using var server = new UiServer(() => "{}", (_, _, _) =>
        {
            called = true;
            return Task.FromResult(UiServer.Json(200, new { }));
        });
        using var socket = new TcpClient();
        await socket.ConnectAsync("127.0.0.1", server.Port, deadline.Token);
        var request = $"POST /api/config HTTP/1.1\r\nHost: localhost\r\nX-ETS2-Token: {server.Token}\r\nContent-Length: 3145728\r\n\r\n";
        await socket.GetStream().WriteAsync(Encoding.ASCII.GetBytes(request), deadline.Token);
        using var reader = new StreamReader(socket.GetStream());
        Assert.Equal("HTTP/1.1 400 Bad Request", await reader.ReadLineAsync(deadline.Token));
        Assert.False(called);
    }

    [Fact]
    public async Task AutomaticJournalSaveDoesNotBlockAndFinalFlushPersistsTheLatestTrip()
    {
        var temp = Directory.CreateTempSubdirectory("ets2-background-journal-");
        using var enteredWrite = new ManualResetEventSlim();
        using var releaseWrite = new ManualResetEventSlim();
        var path = Path.Combine(temp.FullName, "trips.json");
        TripJournal? journal = null;
        try
        {
            journal = new TripJournal(path, backgroundSaves: true, write: (file, snapshot) =>
            {
                enteredWrite.Set();
                if (!releaseWrite.Wait(TimeSpan.FromSeconds(5))) throw new IOException("Timed out waiting for test writer");
                LocalData.WriteFile(file, System.Text.Json.JsonSerializer.Serialize(snapshot));
            });
            var signals = new TripSignals(780, 0, false, false, true, false, false, false, 12, 500, 200, 0, "test-job");
            var freight = new TelemetrySnapshot(false, true, "Cargo", "Lyon", "Turin", 0, 0, 80_000, 12, Signals: signals);
            var time = DateTimeOffset.UnixEpoch;
            journal.Observe(freight, time, 1000);
            Assert.True(await Task.Run(() => enteredWrite.Wait(TimeSpan.FromSeconds(2))));
            var outcome = journal.Observe(freight with
            {
                OnJob = false,
                Signals = signals with { Delivered = true, FinishedAt = 750, DeliveredKm = 80 }
            }, time.AddSeconds(2), 3000);

            Assert.NotNull(outcome);
            Assert.False(File.Exists(path));
            var read = journal.ReadForQueries();
            Assert.Same(read, journal.ReadForQueries());
            releaseWrite.Set();
            journal.Flush();
            Assert.Null(journal.Error);
            Assert.Equal("delivered", Assert.Single(new TripJournal(path).Entries).Result);
        }
        finally
        {
            releaseWrite.Set();
            journal?.Flush();
            temp.Delete(recursive: true);
        }
    }

    [Fact]
    public void RejectsNonFiniteSharedMemoryCoordinates()
    {
        var data = new byte[4400];
        data[0] = 1;
        BitConverter.GetBytes(12u).CopyTo(data, 40);
        BitConverter.GetBytes(1u).CopyTo(data, 52);
        BitConverter.GetBytes(double.NaN).CopyTo(data, 2200);
        Assert.Null(TelemetryReader.Parse(data));
    }

    [Fact]
    public void BoundsDecompressedRecordingLines()
    {
        using var file = new MemoryStream();
        using (var gzip = new GZipStream(file, CompressionMode.Compress, leaveOpen: true))
            gzip.Write(Enumerable.Repeat((byte)'a', 300_000).ToArray());
        file.Position = 0;
        Assert.Throws<InvalidDataException>(() => TelemetryReplay.ReadFile(file, compressed: true));
    }

    private static async Task ReadHeaders(StreamReader reader, CancellationToken cancellation)
    {
        while (await reader.ReadLineAsync(cancellation) is { Length: > 0 }) { }
    }
}
