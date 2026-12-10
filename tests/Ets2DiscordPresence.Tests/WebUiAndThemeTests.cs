using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Ets2DiscordPresence.Tests;

public sealed class WebUiAndThemeTests
{
    [Fact]
    public async Task ThemeDownloadRejectsWrongMediaTypesCorruptFilesAndOversizedResponses()
    {
        static HttpResponseMessage Image(byte[] bytes, string type = "image/jpeg") => new(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(bytes)
            {
                Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(type) }
            }
        };

        var jpeg = ThemeCatalog.ReadEmbeddedDefault();
        using var valid = Image(jpeg);
        Assert.Equal(jpeg, await ThemeCatalog.ReadResponseArtworkAsync(valid, CancellationToken.None));
        using var corrupt = Image(jpeg[..^2]);
        Assert.Null(await ThemeCatalog.ReadResponseArtworkAsync(corrupt, CancellationToken.None));
        using var wrongType = Image(jpeg, "text/html");
        Assert.Null(await ThemeCatalog.ReadResponseArtworkAsync(wrongType, CancellationToken.None));
        using var oversized = Image(new byte[6 * 1024 * 1024 + 1]);
        Assert.Null(await ThemeCatalog.ReadResponseArtworkAsync(oversized, CancellationToken.None));
        using var notFound = new HttpResponseMessage(HttpStatusCode.NotFound);
        Assert.Null(await ThemeCatalog.ReadResponseArtworkAsync(notFound, CancellationToken.None));
    }

    [Fact]
    public async Task ReadingThemeArtworkUsesOnlyBundledOrPreviouslyCachedFiles()
    {
        var temp = Directory.CreateTempSubdirectory("ets2-theme-test-");
        try
        {
            var (uncached, _) = await ThemeCatalog.GetArtworkAsync("iberia", temp.FullName);
            Assert.Equal(ThemeCatalog.ReadEmbeddedDefault(), uncached);
            Assert.Empty(temp.EnumerateFiles());

            var path = Path.Combine(temp.FullName, "iberia.jpg");
            await File.WriteAllBytesAsync(path, new byte[3000]);
            Assert.False(ThemeCatalog.IsArtworkCached("iberia", temp.FullName));
            var cacheEntry = ThemeCatalog.ReadEmbeddedDefault().ToArray();
            cacheEntry[5] ^= 1;
            await File.WriteAllBytesAsync(path, cacheEntry);
            Assert.True(ThemeCatalog.IsArtworkCached("iberia", temp.FullName));
            var (cached, _) = await ThemeCatalog.GetArtworkAsync("iberia", temp.FullName);
            Assert.Equal(cacheEntry, cached);
        }
        finally
        {
            temp.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task ThemeCatalogHasAllOfficialDlcCoversAndOfflineNordicDefault()
    {
        Assert.Equal("nordic", ThemeCatalog.DefaultThemeId);
        Assert.True(ThemeCatalog.All.Count >= 13);
        Assert.Equal(ThemeCatalog.All.Count, ThemeCatalog.All.Select(t => t.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var theme in ThemeCatalog.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(theme.NameEn));
            Assert.False(string.IsNullOrWhiteSpace(theme.NameEs));
            Assert.False(string.IsNullOrWhiteSpace(theme.Accent));
            if (!theme.IsDefault)
                Assert.True(ThemeCatalog.IsAllowedThemeUrl(theme.Url), $"Invalid theme URL for {theme.Id}");
        }

        Assert.Equal("nordic", ThemeCatalog.Normalize("../bad"));
        Assert.Equal("nordic", ThemeCatalog.Normalize("NONEXISTENT"));
        Assert.Equal("iberia", ThemeCatalog.Normalize("IBERIA"));

        Assert.False(ThemeCatalog.IsAllowedThemeUrl("http://shared.akamai.steamstatic.com/foo.jpg"));
        Assert.False(ThemeCatalog.IsAllowedThemeUrl("https://evil.example.com/foo.jpg"));
        Assert.False(ThemeCatalog.IsAllowedThemeUrl("https://user@shared.akamai.steamstatic.com/foo.jpg"));

        var (bytes, mime) = await ThemeCatalog.GetArtworkAsync("nordic");
        Assert.Equal("image/jpeg", mime);
        Assert.True(bytes.Length > 50_000);
    }

    [Fact]
    public async Task UiServerInjectsTokenEnforcesAuthAndStreamsSseState()
    {
        using var server = new UiServer(
            () => "{\"status\":\"ok\",\"version\":\"1.0.0\"}",
            (method, path, body) => Task.FromResult(UiServer.Json(200, new { echoMethod = method, echoPath = path, echoBody = body })));

        using var http = new HttpClient { BaseAddress = new Uri(server.Url) };

        var html = await http.GetStringAsync("/");
        Assert.DoesNotContain("__ETS2_TOKEN__", html);
        Assert.Contains($"content=\"{server.Token}\"", html);

        var styles = await http.GetAsync("/styles.css");
        var appJs = await http.GetAsync("/app.js");
        Assert.Equal(HttpStatusCode.OK, styles.StatusCode);
        Assert.Equal(HttpStatusCode.OK, appJs.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/state")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/events")).StatusCode);

        using var stateReq = new HttpRequestMessage(HttpMethod.Get, "/api/state");
        stateReq.Headers.Add("X-ETS2-Token", server.Token);
        var stateResp = await http.SendAsync(stateReq);
        Assert.Equal(HttpStatusCode.OK, stateResp.StatusCode);
        Assert.Contains("\"version\":\"1.0.0\"", await stateResp.Content.ReadAsStringAsync());

        using var sseResp = await http.GetAsync($"/api/events?token={server.Token}", HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(HttpStatusCode.OK, sseResp.StatusCode);
        Assert.StartsWith("text/event-stream", sseResp.Content.Headers.ContentType?.ToString());
        await using var stream = await sseResp.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var line = await reader.ReadLineAsync();
        Assert.NotNull(line);
        Assert.StartsWith("data: {", line);
    }

    [Fact]
    public void PresenceFormatterHandles4PhaseCustomTemplatesDiscreetModeAndSegmentCollapse()
    {
        var freight = new TelemetrySnapshot(
            false, true, "Excavator", "Oslo", "Bergen", 100, 200, 125_000, 12,
            Signals: new TripSignals(100, 0, false, false, true, false, false, false, 20f, 1000f, 300, 0, "k1"),
            Truck: new TruckInfo("Volvo", "FH16", 400, 800));

        var roam = new TelemetrySnapshot(
            false, false, "", "", "", 0, 0, 0, 12,
            Truck: new TruckInfo("Scania", "S730", 500, 1000));

        var templates = new PhaseTemplate[]
        {
            new("{status} · {cargo}", "{country} · {city} · {truck}"),
            new("{cargo} · {progress}", "{route} · {distance}"),
            new("{status}", "{route} · {truck}"),
            new("{status}", "Euro Truck Simulator 2")
        };

        var settings = new AppSettings(
            Language: "en",
            DiscordLanguage: "en",
            Options: new AppOptions(UseCustomTemplates: true, PhaseTemplates: templates));

        // Free roam should collapse empty {cargo} without leaving orphan middots
        var roamCard = PresenceFormatter.Format(roam, "Oslo", settings, "NO");
        Assert.Equal("Driving through Norway", roamCard.Details);
        Assert.Equal("Norway · Near Oslo · Scania S730", roamCard.State);

        // Delivery uses StageDelivery = 1
        var deliveryCard = PresenceFormatter.Format(freight, "Drammen", settings, "NO");
        Assert.Equal("Delivering Excavator", deliveryCard.Details);
        Assert.Equal("Oslo → Bergen · 125 km remaining", deliveryCard.State);

        // Discreet mode always collapses to minimal game-only presence
        var discreet = settings with { Options = settings.Features with { DiscordMode = "private" } };
        var privateCard = PresenceFormatter.Format(freight, "Drammen", discreet, "NO");
        Assert.Equal("Playing Euro Truck Simulator 2", privateCard.Details);
        Assert.Equal("", privateCard.State);

        // Unknown token reporter catches typos without mutating
        Assert.Equal(["{bogus}", "{nada}"], PresenceFormatter.UnknownTokens("{cargo} · {bogus} · {nada}"));
    }

    [Fact]
    public void StartupDiagnosticsPassesAllEmbeddedResourceChecks()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"ets2-diag-{Guid.NewGuid():N}.json");
        try
        {
            var exit = StartupDiagnostics.Run(["--self-test", "--diagnostics-json", "--output", temp]);
            Assert.Equal(0, exit);
            var doc = JsonDocument.Parse(File.ReadAllText(temp)).RootElement;
            Assert.Equal("1.2.0", doc.GetProperty("version").GetString());
            Assert.True(doc.GetProperty("dataAvailable").GetBoolean());
            Assert.True(doc.GetProperty("resources").GetProperty("nordic-cover.jpg").GetBoolean());
            Assert.True(doc.GetProperty("resources").GetProperty("logo.png").GetBoolean());
            Assert.True(doc.GetProperty("resources").GetProperty("ets2.ui.index.html").GetBoolean());
            Assert.True(doc.GetProperty("resources").GetProperty("ets2.ui.styles.css").GetBoolean());
            Assert.True(doc.GetProperty("resources").GetProperty("ets2.ui.app.js").GetBoolean());
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
