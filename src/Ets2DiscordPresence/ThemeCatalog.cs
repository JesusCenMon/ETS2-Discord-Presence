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
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(12) };

    internal static IReadOnlyList<ThemeInfo> All { get; } =
    [
        new("nordic", "NH", "Nordic Horizons", "Nordic Horizons",
            "DEFAULT · OFFLINE", "PREDETERMINADO · OFFLINE",
            "Volvo FH16 780 crossing the Norwegian Atlantic coastal bridge.",
            "Volvo FH16 780 cruzando la carretera atlántica noruega.",
            "#f0a828", "#6cb4f0", "18, 22, 28", null, "nordic-cover.jpg", IsDefault: true),

        new("iceland", "IS", "Iceland", "Islandia",
            "NORTHERN LIGHTS", "AURORA BOREAL",
            "Volvo FH16 XL beneath northern lights and basalt waterfalls.",
            "Volvo FH16 XL bajo auroras boreales y cascadas basálticas.",
            "#3ed49e", "#e5c166", "14, 24, 22",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3796990/a40607abf978b384420ae5fd86c3ac0124d08123/page_bg_raw.jpg"),

        new("ireland", "IE", "Isle of Ireland", "Isla de Irlanda",
            "ATLANTIC COAST", "COSTA ATLÁNTICA",
            "Coastal stone tunnel pass under dramatic Atlantic storm light.",
            "Paso costero esculpido en roca bajo tormenta atlántica.",
            "#56cc7c", "#d8bc6a", "15, 23, 18",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3851260/3135ee0b81f99d4d365f601b2200071ec13bf48f/page_bg_raw.jpg"),

        new("coaches", "BUS", "Coaches", "Autocares (Coaches)",
            "PASSENGER TRANSPORT", "TRANSPORTE DE PASAJEROS",
            "Scania Touring, Volvo 9700 DD and MAN Lion's Coach at sunset.",
            "Scania Touring, Volvo 9700 DD y MAN Lion's Coach al atardecer.",
            "#f29938", "#7eaee0", "26, 19, 16",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/3809270/cc46ecc0e48ee734c92268ea2fc45504cc5abf7a/page_bg_raw.jpg"),

        new("greece", "GR", "Greece", "Grecia",
            "AEGEAN SEA", "MAR EGEO",
            "Aegean cargo port, ferry vessels and Mediterranean sun.",
            "Puerto comercial del Egeo, ferris y rutas mediterráneas.",
            "#3eaef5", "#f0be58", "15, 22, 30",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/2604420/ss_ed8ed7de65cdb7273335846e823460a2ef5424e8.1920x1080.jpg"),

        new("balkans", "WB", "West Balkans", "Balcanes Occidentales",
            "ADRIATIC COAST", "COSTA ADRIÁTICA",
            "Adriatic coastal cable-stayed bridge and mountain bays.",
            "Puente atirantado sobre el Adriático y bahías montañosas.",
            "#4ea2e6", "#e5a05e", "16, 21, 28",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/2004210/ss_671b9a1ba60a843cd8faa3432f7ce57f2bee204a.1920x1080.jpg"),

        new("iberia", "IB", "Iberia", "Iberia",
            "IBERIAN PENINSULA", "PENÍNSULA IBÉRICA",
            "Renault T hauling freight through sunny Spanish streets.",
            "Renault T cruzando calles españolas bajo luz cálida del sur.",
            "#f08a35", "#f2c65e", "28, 19, 14",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1209460/ss_749a76015d053c61a9bfc1b813b0383e11f8dc61.1920x1080.jpg"),

        new("blacksea", "BS", "Road to the Black Sea", "Camino al Mar Negro",
            "DANUBE TWILIGHT", "ATARDECER EN EL DANUBIO",
            "Danube Friendship Bridge at evening twilight.",
            "Puente sobre el Danubio al caer la tarde.",
            "#e09c48", "#6e9cd1", "24, 19, 16",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1056760/ss_609f6aed2fa6d960214d81b726d9545d3164445d.1920x1080.jpg"),

        new("baltic", "BT", "Beyond the Baltic Sea", "Más allá del Báltico",
            "BALTIC HARBOR", "PUERTO BÁLTICO",
            "Elevated twin-deck cable highway bridge over Baltic waters.",
            "Viaducto atirantado sobre el puerto báltico.",
            "#42c2ca", "#e2b85c", "14, 22, 25",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/925580/ss_66ac4766b71e1b337129cf0364a30c6109096846.1920x1080.jpg"),

        new("italia", "IT", "Italia", "Italia",
            "MEDITERRANEAN", "MEDITERRÁNEO",
            "Scania carrier rolling past an ancient Italian hilltop town.",
            "Autopista italiana junto a una ciudad amurallada.",
            "#eab248", "#cf834c", "25, 21, 16",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/558244/ss_af2963b3a38bfc5bed7f84a9c68d8beb7a82420b.1920x1080.jpg"),

        new("france", "FR", "Vive la France!", "Vive la France!",
            "VIADUCT ROUTES", "RUTAS Y VIADUCTOS",
            "Red Renault T cruising beneath a monumental stone viaduct.",
            "Renault T rodando bajo un monumental viaducto de piedra.",
            "#789cf0", "#e6a754", "17, 19, 28",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/531130/ss_0d828f1216c13480337a572db465b6f2fd288a3d.1920x1080.jpg"),

        new("scandinavia", "SC", "Scandinavia", "Escandinavia",
            "FJORD CANYONS", "FIORDOS NÓRDICOS",
            "Scania double trailer climbing a granite fjord canyon.",
            "Scania doble remolque entre paredes de granito nórdicas.",
            "#5aa6eb", "#e8b048", "15, 20, 28",
            "https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/304212/988f60149e371134b84b760eee5acad40e23cdbd/ss_988f60149e371134b84b760eee5acad40e23cdbd.1920x1080.jpg"),

        new("special", "ST", "Special Transport", "Transporte Especial",
            "HEAVY HAULAGE", "CARGAS ESPECIALES",
            "Escorted low-loader hauling a patrol boat across a bridge.",
            "Convoy escoltado transportando una embarcación.",
            "#f5b41a", "#8ba5c4", "26, 21, 13",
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

    internal static byte[] ReadEmbeddedDefault()
    {
        using var stream = AppResources.Open("nordic-cover.jpg");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    internal static async Task<(byte[] Bytes, string ContentType)> GetArtworkAsync(
        string? rawId, string? cacheFolder = null, CancellationToken cancellationToken = default)
    {
        var id = Normalize(rawId);
        if (!SafeIdPattern.IsMatch(id) || id == DefaultThemeId)
            return (ReadEmbeddedDefault(), "image/jpeg");

        var info = Get(id);
        if (info.Url is null || !IsAllowedThemeUrl(info.Url))
            return (ReadEmbeddedDefault(), "image/jpeg");

        var themesDir = cacheFolder ?? Path.Combine(LocalData.Folder, "cache", "themes");
        var cachePath = Path.Combine(themesDir, $"{id}.jpg");
        try
        {
            if (File.Exists(cachePath))
            {
                var cached = await File.ReadAllBytesAsync(cachePath, cancellationToken).ConfigureAwait(false);
                if (cached.Length > 2048) return (cached, "image/jpeg");
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        await DownloadGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (File.Exists(cachePath))
            {
                var cached = await File.ReadAllBytesAsync(cachePath, cancellationToken).ConfigureAwait(false);
                if (cached.Length > 2048) return (cached, "image/jpeg");
            }
            using var request = new HttpRequestMessage(HttpMethod.Get, info.Url);
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.OK)
                return (ReadEmbeddedDefault(), "image/jpeg");
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "";
            if (!contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return (ReadEmbeddedDefault(), "image/jpeg");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            var chunk = new byte[32_768];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
            {
                if (buffer.Length + read > 6 * 1024 * 1024)
                    return (ReadEmbeddedDefault(), "image/jpeg");
                buffer.Write(chunk, 0, read);
            }
            var bytes = buffer.ToArray();
            if (bytes.Length < 2048) return (ReadEmbeddedDefault(), "image/jpeg");
            try
            {
                Directory.CreateDirectory(themesDir);
                var tmp = $"{cachePath}.{Guid.NewGuid():N}.tmp";
                try
                {
                    await File.WriteAllBytesAsync(tmp, bytes, cancellationToken).ConfigureAwait(false);
                    File.Move(tmp, cachePath, overwrite: true);
                }
                finally
                {
                    if (File.Exists(tmp)) File.Delete(tmp);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            return (bytes, "image/jpeg");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            if (cancellationToken.IsCancellationRequested) throw;
            return (ReadEmbeddedDefault(), "image/jpeg");
        }
        finally
        {
            DownloadGate.Release();
        }
    }
}
