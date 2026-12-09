using System.Net;
using System.Text.Json;
using Ets2DiscordPresence;

internal static class Verify
{
    [STAThread]
    private static async Task<int> Main(string[] args)
    {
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
}
