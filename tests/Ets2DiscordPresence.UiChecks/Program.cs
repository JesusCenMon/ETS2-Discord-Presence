using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Ets2DiscordPresence;

internal static class Verify
{
    [STAThread]
    private static async Task<int> Main(string[] args)
    {
        if (args.Contains("--benchmark"))
        {
            BenchmarkJournal();
            return 0;
        }
        Console.WriteLine("Running ETS2 Discord Presence WebView2/UiServer smoke checks...");

        var diagExit = StartupDiagnostics.Run(["--self-test"]);
        if (diagExit != 0)
        {
            Console.Error.WriteLine("FAIL: StartupDiagnostics self-test returned non-zero.");
            return 1;
        }
        Console.WriteLine("PASS: StartupDiagnostics verified all embedded UI and telemetry resources.");

        using var server = new UiServer(
            () => JsonSerializer.Serialize(new { ok = true, version = DesktopServices.Version.ToString(3) }),
            async (method, path, body) =>
            {
                if (method == "GET" && path.StartsWith("/api/theme-art/", StringComparison.Ordinal))
                {
                    var id = path["/api/theme-art/".Length..];
                    var (bytes, mime) = await ThemeCatalog.GetArtworkAsync(id);
                    return new UiServer.HttpResponseData(200, mime, bytes);
                }
                return UiServer.Json(200, new { ok = true });
            });

        using var client = new HttpClient { BaseAddress = new Uri(server.Url) };

        var html = await client.GetStringAsync("/");
        if (!html.Contains(server.Token, StringComparison.Ordinal) || html.Contains("__ETS2_TOKEN__", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("FAIL: Token injection check failed.");
            return 1;
        }
        Console.WriteLine("PASS: index.html embeds ephemeral session token cleanly.");

        var unauth = await client.GetAsync("/api/state");
        if (unauth.StatusCode != HttpStatusCode.Unauthorized)
        {
            Console.Error.WriteLine($"FAIL: Expected 401 on unauthenticated /api/state, got {unauth.StatusCode}.");
            return 1;
        }
        Console.WriteLine("PASS: /api/state rejects missing token.");

        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/state");
        req.Headers.Add("X-ETS2-Token", server.Token);
        var auth = await client.SendAsync(req);
        if (auth.StatusCode != HttpStatusCode.OK)
        {
            Console.Error.WriteLine($"FAIL: Authenticated /api/state returned {auth.StatusCode}.");
            return 1;
        }
        Console.WriteLine("PASS: Authenticated /api/state succeeds.");

        var nordicResp = await client.GetAsync($"/api/theme-art/nordic?token={server.Token}");
        var nordicBytes = await nordicResp.Content.ReadAsByteArrayAsync();
        if (nordicResp.StatusCode != HttpStatusCode.OK || nordicBytes.Length < 10_000)
        {
            Console.Error.WriteLine("FAIL: Embedded Nordic Horizons offline cover failed to serve.");
            return 1;
        }
        Console.WriteLine($"PASS: Embedded Nordic Horizons cover served ({nordicBytes.Length} bytes).");

        var cssResp = await client.GetAsync("/styles.css");
        var jsResp = await client.GetAsync("/app.js");
        if (!cssResp.IsSuccessStatusCode || !jsResp.IsSuccessStatusCode)
        {
            Console.Error.WriteLine("FAIL: Static /styles.css or /app.js failed.");
            return 1;
        }
        Console.WriteLine("PASS: Static UI assets served cleanly.");
        return 0;
    }
    private static void BenchmarkJournal()
    {
        var temp = Directory.CreateTempSubdirectory("ets2-engine-benchmark-");
        try
        {
            Console.WriteLine($"Runtime {Environment.Version} | {Environment.OSVersion.VersionString} | {Environment.ProcessorCount} logical CPUs");
            foreach (var count in new[] { 1000, 10_000, 50_000 })
            {
                var entries = Enumerable.Range(0, count).Select(i => new TripEntry(
                    Guid.NewGuid(), "synthetic-job", "Lyon", "Turin", "Synthetic cargo",
                    DateTimeOffset.UnixEpoch.AddHours(i), DateTimeOffset.UnixEpoch.AddHours(i + 1),
                    "delivered", 580, 3600)).ToList();
                foreach (var buffered in new[] { true, false })
                {
                    var path = Path.Combine(temp.FullName, $"trips-{count}-{buffered}.json");
                    LocalData.WriteFile(path, JsonSerializer.Serialize(new JournalData(entries, [], [])));
                    var journal = buffered
                        ? new TripJournal(path, write: (file, snapshot) => LocalData.WriteFile(file, JsonSerializer.Serialize(snapshot)))
                        : new TripJournal(path);
                    var times = new double[7];
                    var allocations = new long[7];
                    for (var run = 0; run < times.Length; run++)
                    {
                        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
                        var start = Stopwatch.GetTimestamp();
                        if (!journal.UpdateDetails(entries[0].Id, $"Synthetic edit {run}", "", false))
                            throw new IOException("Could not save synthetic journal");
                        times[run] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                        allocations[run] = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
                    }
                    var warm = times.Skip(1).Order().ToArray();
                    var warmAllocated = allocations.Skip(1).Order().ToArray();
                    var mode = buffered ? "buffered" : "streamed";
                    Console.WriteLine($"{count,6} trips | {mode} | first {times[0],7:F2} ms | warm median {(warm[2] + warm[3]) / 2,7:F2} ms | allocated {(warmAllocated[2] + warmAllocated[3]) / 2:N0} B | file {new FileInfo(path).Length:N0} B");
                }
            }
        }
        finally { temp.Delete(recursive: true); }
    }
}
