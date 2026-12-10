using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;

namespace Ets2DiscordPresence;

internal sealed record ThemeInfo(
    string Id,
    string Badge,
    string NameEn,
    string NameEs,
    string TagEn,
    string TagEs,
    string DescEn,
    string DescEs,
    string Accent,
    string Warm,
    string TintRgb,
    string? Url,
    string? EmbeddedResource = null,
    bool IsDefault = false);

internal static class ThemeCatalog
{
    internal const string DefaultThemeId = "nordic";
    private static readonly Regex SafeIdPattern = new(@"^[a-z0-9_-]{2,24}$", RegexOptions.Compiled);
    private static readonly SemaphoreSlim DownloadGate = new(3, 3);
    private const int MaximumArtworkBytes = 6 * 1024 * 1024;
    private const long MaximumCacheBytes = 64 * 1024 * 1024;
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false });
    private static readonly ConcurrentDictionary<string, Lazy<Task<byte[]?>>> Downloads = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Lazy<byte[]> EmbeddedDefault = new(LoadEmbeddedDefault);
    private static long cacheRevision;
    internal static long CacheRevision => Interlocked.Read(ref cacheRevision);

    internal static IReadOnlyList<ThemeInfo> All { get; } =
    [
        new("nordic", "NH", "Nordic Horizons", "Nordic Horizons",
            "Default · Offline", "Predeterminado · Offline",
            "Volvo FH16 780 crossing the Norwegian Atlantic coastal bridge.",
            "Volvo FH16 780 cruzando la carretera atlántica noruega.",
            "#eab338", "#6cb4f0", "20, 23, 28", null, "nordic-cover.jpg", IsDefault: true),

        new("iceland", "IS", "Iceland", "Islandia",
            "Northern Lights", "Aurora boreal",
            "Volvo FH16 XL beneath northern lights and basalt waterfalls.",
            "Volvo FH16 XL bajo auroras boreales y cascadas basálticas.",
            "#3ed49e", "#e5c166", "16, 24, 23",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3796990/a40607abf978b384420ae5fd86c3ac0124d08123/page_bg_raw.jpg"),

        new("ireland", "IE", "Isle of Ireland", "Isla de Irlanda",
            "Atlantic Coast", "Costa atlántica",
            "Coastal stone tunnel pass under dramatic Atlantic storm light.",
            "Paso costero esculpido en roca bajo tormenta atlántica.",
            "#54c97a", "#d8bc6a", "17, 24, 20",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3851260/3135ee0b81f99d4d365f601b2200071ec13bf48f/page_bg_raw.jpg"),

        new("coaches", "BUS", "Coaches", "Autocares (Coaches)",
            "Passenger Transport", "Transporte de pasajeros",
            "Scania Touring, Volvo 9700 DD and MAN Lion's Coach at sunset.",
            "Scania Touring, Volvo 9700 DD y MAN Lion's Coach al atardecer.",
            "#ee9b3d", "#7eaee0", "26, 21, 18",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3809270/cc46ecc0e48ee734c92268ea2fc45504cc5abf7a/page_bg_raw.jpg"),

        new("greece", "GR", "Greece", "Grecia",
            "Aegean Sea", "Mar Egeo",
            "Aegean cargo port, ferry vessels and Mediterranean sun.",
            "Puerto comercial del Egeo, ferris y rutas mediterráneas.",
            "#47aef0", "#f0be58", "17, 23, 30",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/2604420/ss_ed8ed7de65cdb7273335846e823460a2ef5424e8.1920x1080.jpg"),

        new("balkans", "WB", "West Balkans", "Balcanes Occidentales",
            "Adriatic Coast", "Costa adriática",
            "Adriatic coastal cable-stayed bridge and mountain bays.",
            "Puente atirantado sobre el Adriático y bahías montañosas.",
            "#54a4e6", "#e5a05e", "18, 22, 28",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/2004210/ss_671b9a1ba60a843cd8faa3432f7ce57f2bee204a.1920x1080.jpg"),

        new("iberia", "IB", "Iberia", "Iberia",
            "Iberian Peninsula", "Península Ibérica",
            "Renault T hauling freight through sunny Spanish streets.",
            "Renault T cruzando calles españolas bajo luz cálida del sur.",
            "#eb8d3b", "#f2c65e", "27, 21, 17",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1209460/ss_749a76015d053c61a9bfc1b813b0383e11f8dc61.1920x1080.jpg"),

        new("blacksea", "BS", "Road to the Black Sea", "Camino al Mar Negro",
            "Danube Twilight", "Atardecer en el Danubio",
            "Danube Friendship Bridge at evening twilight.",
            "Puente sobre el Danubio al caer la tarde.",
            "#df9e4b", "#6e9cd1", "25, 21, 18",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1056760/ss_609f6aed2fa6d960214d81b726d9545d3164445d.1920x1080.jpg"),

        new("baltic", "BT", "Beyond the Baltic Sea", "Más allá del Báltico",
            "Baltic Harbor", "Puerto báltico",
            "Elevated twin-deck cable highway bridge over Baltic waters.",
            "Viaducto atirantado sobre el puerto báltico.",
            "#46c0c8", "#e2b85c", "16, 23, 26",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/925580/ss_66ac4766b71e1b337129cf0364a30c6109096846.1920x1080.jpg"),

        new("italia", "IT", "Italia", "Italia",
            "Mediterranean", "Mediterráneo",
            "Scania carrier rolling past an ancient Italian hilltop town.",
            "Autopista italiana junto a una ciudad amurallada.",
            "#e8b24c", "#cf834c", "26, 22, 18",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/558244/ss_af2963b3a38bfc5bed7f84a9c68d8beb7a82420b.1920x1080.jpg"),

        new("france", "FR", "Vive la France!", "Vive la France!",
            "Viaduct Routes", "Rutas y viaductos",
            "Red Renault T cruising beneath a monumental stone viaduct.",
            "Renault T rodando bajo un monumental viaducto de piedra.",
            "#7a9eef", "#e6a754", "19, 21, 28",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/531130/ss_0d828f1216c13480337a572db465b6f2fd288a3d.1920x1080.jpg"),

        new("scandinavia", "SC", "Scandinavia", "Escandinavia",
            "Fjord Canyons", "Fiordos nórdicos",
            "Scania double trailer climbing a granite fjord canyon.",
            "Scania doble remolque entre paredes de granito nórdicas.",
            "#5da8eb", "#e8b048", "17, 21, 28",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/304212/988f60149e371134b84b760eee5acad40e23cdbd/ss_988f60149e371134b84b760eee5acad40e23cdbd.1920x1080.jpg"),

        new("special", "ST", "Special Transport", "Transporte Especial",
            "Heavy Haulage", "Cargas especiales",
            "Escorted low-loader hauling a patrol boat across a bridge.",
            "Convoy escoltado transportando una embarcación.",
            "#f0b224", "#8ba5c4", "26, 22, 16",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/558245/ss_2cf299a6381e0a32cd9171b03625e9a618286194.1920x1080.jpg")
    ];

    private static readonly Dictionary<string, ThemeInfo> ById =
        All.ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);

    internal static string Normalize(string? id) =>
        id is not null && ById.ContainsKey(id.Trim()) ? id.Trim().ToLowerInvariant() : DefaultThemeId;

    internal static ThemeInfo Get(string? id) => ById[Normalize(id)];

    internal static bool IsAllowedThemeUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || !Uri.TryCreate(raw, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0) return false;
        var host = uri.Host.ToLowerInvariant();
        return host is "shared.akamai.steamstatic.com" or "store.akamai.steamstatic.com" or "shared.fastly.steamstatic.com";
    }

    internal static byte[] ReadEmbeddedDefault() => EmbeddedDefault.Value;

    private static byte[] LoadEmbeddedDefault()
    {
        using var stream = AppResources.Open("nordic-cover.jpg");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    internal static async Task<(byte[] Bytes, string ContentType)> GetArtworkAsync(
        string? rawId, string? cacheFolder = null, CancellationToken cancellationToken = default,
        bool allowDownload = false)
    {
        var id = Normalize(rawId);
        if (!SafeIdPattern.IsMatch(id) || id == DefaultThemeId)
            return (ReadEmbeddedDefault(), "image/jpeg");

        var info = Get(id);
        if (info.Url is null || !IsAllowedThemeUrl(info.Url))
            return (ReadEmbeddedDefault(), "image/jpeg");

        var themesDir = cacheFolder ?? Path.Combine(LocalData.Folder, "cache", "themes");
        var cachePath = Path.Combine(themesDir, $"{id}.jpg");
        var cached = await ReadCachedAsync(cachePath, cancellationToken).ConfigureAwait(false);
        if (cached is not null || !allowDownload)
            return (cached ?? ReadEmbeddedDefault(), "image/jpeg");

        var job = Downloads.GetOrAdd(cachePath, path => new(
            () => DownloadAndCacheAsync(info.Url, path), LazyThreadSafetyMode.ExecutionAndPublication));
        try
        {
            return (await job.Value.WaitAsync(cancellationToken).ConfigureAwait(false) ?? ReadEmbeddedDefault(), "image/jpeg");
        }
        finally
        {
            // One caller canceling its wait must not cancel a download another caller still needs.
            if (job.Value.IsCompleted) Downloads.TryRemove(new KeyValuePair<string, Lazy<Task<byte[]?>>>(cachePath, job));
            else _ = RemoveDownloadWhenDoneAsync(cachePath, job);
        }
    }

    private static async Task RemoveDownloadWhenDoneAsync(string path, Lazy<Task<byte[]?>> job)
    {
        try { await job.Value.ConfigureAwait(false); }
        finally { Downloads.TryRemove(new KeyValuePair<string, Lazy<Task<byte[]?>>>(path, job)); }
    }

    internal static bool IsArtworkCached(string id, string folder)
    {
        if (id == DefaultThemeId) return true;
        if (!ById.ContainsKey(id)) return false;
        try
        {
            using var file = File.OpenRead(Path.Combine(folder, id + ".jpg"));
            if (file.Length is <= 2048 or > MaximumArtworkBytes) return false;
            if (file.ReadByte() != 0xff || file.ReadByte() != 0xd8 || file.ReadByte() != 0xff) return false;
            file.Seek(-2, SeekOrigin.End);
            return file.ReadByte() == 0xff && file.ReadByte() == 0xd9;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static bool IsJpeg(byte[] bytes) =>
        bytes.Length is > 2048 and <= MaximumArtworkBytes
        && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff
        && bytes[^2] == 0xff && bytes[^1] == 0xd9;

    private static async Task<byte[]?> ReadCachedAsync(string path, CancellationToken cancellation)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var file = File.OpenRead(path);
            if (file.Length is <= 2048 or > MaximumArtworkBytes) return null;
            var bytes = new byte[(int)file.Length];
            await file.ReadExactlyAsync(bytes, cancellation).ConfigureAwait(false);
            return IsJpeg(bytes) ? bytes : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private static async Task<byte[]?> DownloadAndCacheAsync(string url, string path)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var cancellation = deadline.Token;
        try
        {
            await DownloadGate.WaitAsync(cancellation).ConfigureAwait(false);
            try
            {
                var cached = await ReadCachedAsync(path, cancellation).ConfigureAwait(false);
                if (cached is not null) return cached;

                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false);
                var bytes = await ReadResponseArtworkAsync(response, cancellation).ConfigureAwait(false);
                if (bytes is null) return null;

                try
                {
                    LocalData.WriteFile(path, bytes);
                    TrimCache(Path.GetDirectoryName(path)!, path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                finally { Interlocked.Increment(ref cacheRevision); }
                return bytes;
            }
            finally { DownloadGate.Release(); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or HttpRequestException or OperationCanceledException)
        {
            return null;
        }
    }

    internal static async Task<byte[]?> ReadResponseArtworkAsync(HttpResponseMessage response, CancellationToken cancellation)
    {
        if (response.StatusCode != HttpStatusCode.OK ||
            !string.Equals(response.Content.Headers.ContentType?.MediaType, "image/jpeg", StringComparison.OrdinalIgnoreCase) ||
            response.Content.Headers.ContentLength > MaximumArtworkBytes)
            return null;

        await using var input = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
        using var output = new MemoryStream();
        var buffer = new byte[32_768];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellation).ConfigureAwait(false)) != 0)
        {
            if (output.Length + read > MaximumArtworkBytes) return null;
            output.Write(buffer, 0, read);
        }
        var bytes = output.ToArray();
        if (response.Content.Headers.ContentLength is { } length && bytes.Length != length) return null;
        return IsJpeg(bytes) ? bytes : null;
    }

    private static void TrimCache(string folder, string selectedArtwork)
    {
        var entries = new DirectoryInfo(folder).EnumerateFiles("*.jpg")
            .Where(file => ById.ContainsKey(Path.GetFileNameWithoutExtension(file.Name)))
            .OrderBy(file => file.LastWriteTimeUtc)
            .ToArray();
        var total = entries.Sum(file => file.Length);
        foreach (var entry in entries)
        {
            if (total <= MaximumCacheBytes) break;
            if (string.Equals(entry.FullName, selectedArtwork, StringComparison.OrdinalIgnoreCase)) continue;
            var length = entry.Length;
            entry.Delete();
            total -= length;
        }
    }
}
