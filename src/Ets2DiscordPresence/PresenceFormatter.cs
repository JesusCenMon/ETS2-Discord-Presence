using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ets2DiscordPresence;

internal sealed record PresenceText(string Details, string State, DateTime? Started = null, string? Image = null);
internal sealed record MapCity(string Name, double X, double Z, string? Id, string? Country = null);

internal sealed class CityLookup
{
    private const int CellSize = 8000;
    private readonly List<MapCity> cities;
    private readonly Dictionary<(int X, int Z), List<MapCity>> cells = [];
    public IReadOnlyList<MapCity> Cities => cities;
    public int Rejected { get; }
    public int DuplicateIds { get; }
    public int DuplicatePositions { get; }
    public int Identified => cities.Count(city => !string.IsNullOrWhiteSpace(city.Id));
    public int RecognizedCountries => cities.Select(city => city.Country).OfType<string>().Distinct().Count();
    public MapCity? FindDestination(string name, string? id) =>
        (string.IsNullOrWhiteSpace(id) ? null : cities.Find(city => string.Equals(city.Id, id, StringComparison.OrdinalIgnoreCase)))
        ?? cities.Find(city => CultureInfo.CurrentCulture.CompareInfo.Compare(city.Name, name,
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0);

    public CityLookup(Stream source)
    {
        cities = new();
        using var document = JsonDocument.Parse(source);
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var positions = new Dictionary<string, List<MapCity>>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in document.RootElement.GetProperty("citiesList").EnumerateArray())
        {
            var name = StringProperty(item, "realName");
            if (string.IsNullOrWhiteSpace(name) || !item.TryGetProperty("x", out var xValue)
                || !TryCoordinate(xValue, out var x) || !item.TryGetProperty("z", out var zValue) || !TryCoordinate(zValue, out var z))
            {
                Rejected++;
                continue;
            }
            var id = StringProperty(item, "gameName")?.Trim();
            var city = new MapCity(name.Trim(), x, z, id, Countries.Normalize(StringProperty(item, "country")));
            if (!string.IsNullOrWhiteSpace(id) && !ids.Add(id)) DuplicateIds++;
            if (!positions.TryGetValue(city.Name, out var matching)) positions[city.Name] = matching = [];
            if (matching.Any(other => Math.Abs(other.X - x) <= 20 && Math.Abs(other.Z - z) <= 20)) DuplicatePositions++;
            matching.Add(city);
            cities.Add(city);
            var cell = (Cell(x), Cell(z));
            if (!cells.TryGetValue(cell, out var bucket)) cells[cell] = bucket = [];
            bucket.Add(city);
            if (cities.Count > 20_000) throw new InvalidDataException("Catálogo de ciudades demasiado grande.");
        }
        if (cities.Count == 0 || cities.Count > 20_000) throw new InvalidDataException("Catálogo de ciudades vacío o demasiado grande.");
    }

    private static string? StringProperty(JsonElement element, string key) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(key, out var value)
            && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int Cell(double value) => (int)Math.Floor(value / CellSize);

    private IEnumerable<MapCity> Candidates(double x, double z, double range)
    {
        if (!double.IsFinite(x) || !double.IsFinite(z) || Math.Abs(x) > 2_100_000 || Math.Abs(z) > 2_100_000) yield break;
        for (var column = Cell(x - range); column <= Cell(x + range); column++)
            for (var row = Cell(z - range); row <= Cell(z + range); row++)
                if (cells.TryGetValue((column, row), out var bucket))
                    foreach (var city in bucket) yield return city;
    }

    private static bool TryCoordinate(JsonElement value, out double number) =>
        double.TryParse(value.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number)
        && double.IsFinite(number) && Math.Abs(number) <= 2_000_000;

    public string? FindCountry(double x, double z)
    {
        if (!double.IsFinite(x) || !double.IsFinite(z)) return null;
        const double range = 14_000;
        var nearest = Candidates(x, z, range).Select(city => (City: city, Distance: Math.Sqrt((city.X - x) * (city.X - x) + (city.Z - z) * (city.Z - z))))
            .Where(candidate => candidate.Distance <= range).OrderBy(candidate => candidate.Distance);
        using var matches = nearest.GetEnumerator();
        if (!matches.MoveNext() || matches.Current.City.Country is not { } country) return null;
        var distance = matches.Current.Distance;
        while (matches.MoveNext())
        {
            if (matches.Current.Distance >= distance + 650) break;
            if (matches.Current.City.Country is { } other && other != country) return null;
        }
        return country;
    }

    public string? FindNearby(double x, double z)
    {
        if (!double.IsFinite(x) || !double.IsFinite(z) || cities.Count == 0) return null;
        MapCity? nearest = null;
        var distanceSquared = 8000.0 * 8000.0;
        foreach (var city in Candidates(x, z, 8000))
        {
            var dx = city.X - x;
            var dz = city.Z - z;
            var candidate = dx * dx + dz * dz;
            if (candidate >= distanceSquared) continue;
            distanceSquared = candidate;
            nearest = city;
        }
        return nearest?.Name;
    }
}

internal static class PresencePrivacy
{
    internal static AppSettings Apply(AppSettings settings, bool? onJob, bool hideDestination)
    {
        if (settings.Features.DiscordMode == "private")
            return settings with { ShowCity = false, ShowCountry = false, ShowRoute = false, ShowCargo = false, ShowDistance = false,
                Options = settings.Features with { DeliveryTemplate = null, RoamTemplate = null } };
        if (settings.Features.DiscordMode == "stream")
            settings = settings with { ShowRoute = false, ShowCargo = false, ShowDistance = false,
                Options = settings.Features with { DeliveryTemplate = null, RoamTemplate = null } };
        if (hideDestination || onJob == true && settings.Features.HideDeliveryLocation)
            return settings with { ShowCity = false, ShowCountry = false, ShowRoute = false };
        if (onJob == false && settings.Features.HideRoamingLocation) return settings with { ShowCity = false, ShowCountry = false };
        return settings;
    }

    internal static (string Route, string Distance) Overlay(AppSettings visibility, TelemetrySnapshot? trip,
        bool sharing, string idle, string distance)
    {
        if (!sharing || !visibility.ShowRoute) return ("", "");
        if (trip is not { OnJob: true, Paused: false })
            return (string.IsNullOrWhiteSpace(visibility.Features.ObsWaiting) ? idle : visibility.Features.ObsWaiting, "");
        return ($"{trip.SourceCity}  →  {trip.DestinationCity}", visibility.ShowDistance ? distance : "");
    }
}

internal static class PresenceFormatter
{
    internal const int StageRoam = 0;
    internal const int StageDelivery = 1;
    internal const int StageCoach = 2;
    internal const int StagePaused = 3;

    internal static string ScreenTitle(GameScreen screen, bool coach, bool english) => (screen, coach, english) switch
    {
        (GameScreen.Photo, _, false) => "Tomando fotos",
        (GameScreen.Photo, _, true) => "Taking photos",
        (GameScreen.Map, _, false) => "Mirando el mapa",
        (GameScreen.Map, _, true) => "Viewing the map",
        (GameScreen.Customize, true, false) => "Personalizando el autobús",
        (GameScreen.Customize, true, true) => "Customizing the coach",
        (_, _, false) => "Personalizando el camión",
        _ => "Customizing the truck"
    };

    public static readonly string[] Fields = ["cargo", "route", "city", "distance"];

    internal static readonly string[] StatusTokensEn =
        ["status", "cargo", "route", "origin", "destination", "city", "country", "distance", "eta", "progress", "truck", "speed", "fuel"];

    internal static readonly string[] StatusTokensEs =
        ["estado", "carga", "ruta", "origen", "destino", "ciudad", "país", "distancia", "llegada", "progreso", "camión", "velocidad", "combustible"];

    private static readonly Dictionary<string, string> TokenAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["status"] = "status", ["estado"] = "status",
        ["cargo"] = "cargo", ["carga"] = "cargo",
        ["route"] = "route", ["ruta"] = "route",
        ["origin"] = "origin", ["origen"] = "origin",
        ["destination"] = "destination", ["destino"] = "destination",
        ["city"] = "city", ["ciudad"] = "city",
        ["country"] = "country", ["país"] = "country", ["pais"] = "country",
        ["distance"] = "distance", ["distancia"] = "distance",
        ["eta"] = "eta", ["llegada"] = "eta",
        ["progress"] = "progress", ["progreso"] = "progress",
        ["truck"] = "truck", ["camión"] = "truck", ["camion"] = "truck",
        ["speed"] = "speed", ["velocidad"] = "speed",
        ["fuel"] = "fuel", ["combustible"] = "fuel",
        ["origin_company"] = "origin_company", ["empresa_origen"] = "origin_company",
        ["destination_company"] = "destination_company", ["empresa_destino"] = "destination_company",
        ["trailer_type"] = "trailer_type", ["tipo_remolque"] = "trailer_type"
    };

    private static readonly Regex TagPattern = new(@"\{([a-zA-ZáéíóúñÁÉÍÓÚÑ0-9_]+)\}", RegexOptions.Compiled);

    public static string[] Order(AppSettings settings) =>
        (settings.PresenceOrder ?? (settings.RouteFirst ? ["route", "cargo", "city", "distance"] : Fields))
            .Where(Fields.Contains).Concat(Fields).Distinct().ToArray();

    internal static PhaseTemplate[] DefaultTemplates(bool english) =>
    [
        PresetTemplate(0, StageRoam, english),
        PresetTemplate(0, StageDelivery, english),
        PresetTemplate(0, StageCoach, english),
        PresetTemplate(0, StagePaused, english)
    ];

    internal static PhaseTemplate PresetTemplate(int style, int stage, bool english)
    {
        if (english)
        {
            return (style, stage) switch
            {
                (1, StageRoam) => new("{status} · {country}", "{truck} · {city} · {speed}"),
                (1, StageDelivery) => new("{cargo} · {progress}", "{route} · {distance} · {eta}"),
                (1, StageCoach) => new("{status} · {route}", "{truck} · {distance} · {eta}"),
                (1, StagePaused) => new("{status}", "{truck} · {city}"),
                (2, StageRoam) => new("{status}", "{truck}"),
                (2, StageDelivery) => new("{cargo}", "{truck} · {distance}"),
                (2, StageCoach) => new("{status}", "{truck} · {route}"),
                (2, StagePaused) => new("{status}", "{country}"),
                (_, StageRoam) => new("{status}", "{country} · {city} · {truck}"),
                (_, StageDelivery) => new("{cargo}", "{route} · {city} · {distance}"),
                (_, StageCoach) => new("{status}", "{route} · {city} · {distance}"),
                _ => new("{status}", "Euro Truck Simulator 2")
            };
        }
        return (style, stage) switch
        {
            (1, StageRoam) => new("{estado} · {país}", "{camión} · {ciudad} · {velocidad}"),
            (1, StageDelivery) => new("{carga} · {progreso}", "{ruta} · {distancia} · {llegada}"),
            (1, StageCoach) => new("{estado} · {ruta}", "{camión} · {distancia} · {llegada}"),
            (1, StagePaused) => new("{estado}", "{camión} · {ciudad}"),
            (2, StageRoam) => new("{estado}", "{camión}"),
            (2, StageDelivery) => new("{carga}", "{camión} · {distancia}"),
            (2, StageCoach) => new("{estado}", "{camión} · {ruta}"),
            (2, StagePaused) => new("{estado}", "{país}"),
            (_, StageRoam) => new("{estado}", "{país} · {ciudad} · {camión}"),
            (_, StageDelivery) => new("{carga}", "{ruta} · {ciudad} · {distancia}"),
            (_, StageCoach) => new("{estado}", "{ruta} · {ciudad} · {distancia}"),
            _ => new("{estado}", "Euro Truck Simulator 2")
        };
    }

    internal static int StageFor(TelemetrySnapshot data) =>
        data.Paused ? StagePaused
        : data.Coach ? StageCoach
        : data.OnJob ? StageDelivery
        : StageRoam;

    internal static IReadOnlyDictionary<string, string> BuildTokenValues(
        TelemetrySnapshot data, string? city, AppSettings settings, string? country)
    {
        var english = settings.DiscordLanguage == "en";
        string T(string es, string en) => english ? en : es;
        var stream = settings.Features.DiscordMode == "stream";
        var countryName = settings.SharesCountry ? Countries.Name(country, english) : null;
        var status = data.Paused ? T("Juego en pausa", "Game paused")
            : data.Coach ? (data.OnJob ? T("Ruta de pasajeros", "Passenger route") : T("Conduciendo un autobús", "Driving a coach"))
            : data.OnJob ? T("Entrega en curso", "Delivery in progress")
            : countryName is not null ? T($"Conduciendo por {countryName}", $"Driving through {countryName}")
            : T("Explorando libremente", "Free roaming");

        var truck = string.Join(' ', new[] { data.Truck?.Brand, data.Truck?.Model }.Where(v => !string.IsNullOrWhiteSpace(v)));
        var nearCity = !stream && settings.ShowCity && !string.IsNullOrWhiteSpace(city)
            ? T($"Cerca de {city}", $"Near {city}") : "";
        var cargo = !stream && settings.ShowCargo && data.OnJob && !string.IsNullOrWhiteSpace(data.Cargo)
            ? T($"Entregando {data.Cargo}", $"Delivering {data.Cargo}") : "";
        var route = !stream && settings.ShowRoute && data.OnJob && !string.IsNullOrWhiteSpace(data.DestinationCity)
            ? (!string.IsNullOrWhiteSpace(data.SourceCity)
                ? $"{data.SourceCity} → {data.DestinationCity}"
                : T($"Destino {data.DestinationCity}", $"To {data.DestinationCity}"))
            : "";
        var origin = !stream && settings.ShowRoute && data.OnJob ? data.SourceCity : "";
        var dest = !stream && settings.ShowRoute && data.OnJob ? data.DestinationCity : "";
        var distance = !stream && settings.ShowDistance && data.RemainingKm is { } km
            ? T($"{AppOptions.Distance(Math.Ceiling(km), settings.Features.Miles, "0")} restantes",
                $"{AppOptions.Distance(Math.Ceiling(km), settings.Features.Miles, "0")} remaining") : "";
        var eta = !stream && settings.ShowRoute && data.OnJob && !string.IsNullOrWhiteSpace(data.ArrivalTime)
            ? T($"ETA {data.ArrivalTime}", $"ETA {data.ArrivalTime}") : "";
        var progress = !stream && settings.ShowRoute && data.OnJob && data.Progress is { } pct ? $"{pct}%" : "";
        var speed = data.Signals is { Speed: var s } && float.IsFinite(s)
            ? (settings.Features.Miles ? $"{Math.Abs(s) * 3.6 / 1.609344:N0} mph" : $"{Math.Abs(s) * 3.6:N0} km/h") : "";
        var fuel = data.Truck?.FuelPercent is { } fp ? T($"Comb. {fp:N0}%", $"Fuel {fp:N0}%") : "";

        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["status"] = status,
            ["cargo"] = cargo,
            ["route"] = route,
            ["origin"] = origin,
            ["destination"] = dest,
            ["city"] = nearCity,
            ["country"] = countryName ?? "",
            ["distance"] = distance,
            ["eta"] = eta,
            ["progress"] = progress,
            ["truck"] = truck,
            ["speed"] = speed,
            ["fuel"] = fuel,
            ["origin_company"] = !stream && settings.ShowRoute && data.OnJob ? data.Signals?.OriginCompany ?? "" : "",
            ["destination_company"] = !stream && settings.ShowRoute && data.OnJob ? data.Signals?.DestinationCompany ?? "" : "",
            ["trailer_type"] = !stream && settings.ShowCargo && data.OnJob ? data.Signals?.TrailerType ?? "" : ""
        };
    }

    internal static string RenderLine(string pattern, IReadOnlyDictionary<string, string> values)
    {
        if (string.IsNullOrWhiteSpace(pattern)) return "";
        var segments = new List<string>();
        foreach (var raw in pattern.Split('·'))
        {
            var available = true;
            var rendered = TagPattern.Replace(raw, match =>
            {
                var key = match.Groups[1].Value;
                if (TokenAliases.TryGetValue(key, out var canon) && values.TryGetValue(canon, out var val) && !string.IsNullOrWhiteSpace(val))
                    return val;
                available = false;
                return "";
            }).Trim();
            if (available && rendered.Length > 0)
                segments.Add(rendered);
        }
        return string.Join(" · ", segments);
    }

    internal static string[] UnknownTokens(string? pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern)) return [];
        var unknown = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in TagPattern.Matches(pattern))
        {
            var raw = match.Groups[1].Value;
            if (!TokenAliases.ContainsKey(raw) && seen.Add(raw))
                unknown.Add("{" + raw + "}");
        }
        return unknown.ToArray();
    }

    internal static (PresenceText Card, string RawFirst, string RawSecond) FormatWithTemplate(
        TelemetrySnapshot data, string? city, AppSettings settings, string? country, PhaseTemplate customTemplate)
    {
        var english = settings.DiscordLanguage == "en";
        if (settings.Features.DiscordMode == "private")
        {
            var discreet = english ? "Playing Euro Truck Simulator 2" : "Jugando a Euro Truck Simulator 2";
            return (new PresenceText(discreet, ""), discreet, "");
        }
        var values = BuildTokenValues(data, city, settings, country);
        var rawFirst = RenderLine(customTemplate.First, values);
        var rawSecond = RenderLine(customTemplate.Second, values);
        var details = string.IsNullOrWhiteSpace(rawFirst) ? values["status"] : rawFirst;
        var state = string.IsNullOrWhiteSpace(rawSecond) ? DiscordIdentity.ActivityName : rawSecond;
        return (new PresenceText(Limit(details), Limit(state)), rawFirst, rawSecond);
    }

    public static PresenceText Format(TelemetrySnapshot data, string? city, AppSettings? settings = null, string? country = null)
    {
        settings ??= new AppSettings();
        var english = settings.DiscordLanguage == "en";
        string T(string es, string en) => english ? en : es;
        if (settings.Features.DiscordMode == "private")
            return new PresenceText(T("Jugando a Euro Truck Simulator 2", "Playing Euro Truck Simulator 2"), "");

        if (settings.Features.UseCustomTemplates && settings.Features.PhaseTemplates is { Length: 4 } templates)
        {
            var stage = StageFor(data);
            return FormatWithTemplate(data, city, settings, country, templates[stage]).Card;
        }

        if (data.Paused) return new PresenceText(T("Juego en pausa", "Game paused"), "Euro Truck Simulator 2");
        var location = city is null || !settings.ShowCity ? null : T($"Cerca de {city}", $"Near {city}");
        if (data.OnJob && settings.SharesCountry && settings.Features.DiscordMode == "stream" && Countries.Name(country, english) is { } coarse)
            location = T($"Conduciendo por {coarse}", $"Driving through {coarse}");
        var distance = settings.ShowDistance && data.RemainingKm is { } km
            ? T($"{AppOptions.Distance(Math.Ceiling(km), settings.Features.Miles, "0")} restantes",
                $"{AppOptions.Distance(Math.Ceiling(km), settings.Features.Miles, "0")} remaining") : null;
        var cargo = data.OnJob && settings.ShowCargo && !string.IsNullOrWhiteSpace(data.Cargo)
            ? T($"Entregando {data.Cargo}", $"Delivering {data.Cargo}") : null;
        string? route = null;
        if (data.OnJob && settings.ShowRoute)
        {
            if (!string.IsNullOrWhiteSpace(data.SourceCity) && !string.IsNullOrWhiteSpace(data.DestinationCity))
                route = $"{data.SourceCity} → {data.DestinationCity}";
            else if (data.Coach && !string.IsNullOrWhiteSpace(data.DestinationCity))
                route = T($"Destino {data.DestinationCity}", $"To {data.DestinationCity}");
        }
        var fields = Order(settings).Select(key => key switch
        {
            "cargo" => cargo, "route" => route, "city" => location, "distance" => distance, _ => null
        }).OfType<string>().ToArray();
        if (data.Coach)
        {
            var detailsCoach = data.OnJob ? T("Ruta de pasajeros", "Passenger route")
                : T("Conduciendo un autobús", "Driving a coach");
            var countryName = settings.SharesCountry ? Countries.Name(country, english) : null;
            var locationCoach = countryName is null || data.OnJob && location is not null ? null
                : T($"Conduciendo por {countryName}", $"Driving through {countryName}");
            var stateCoach = string.Join(" · ", (data.OnJob ? fields.Append(locationCoach) : fields.Prepend(locationCoach)).OfType<string>());
            return new PresenceText(detailsCoach, Limit(stateCoach.Length > 0 ? stateCoach : DiscordIdentity.ActivityName));
        }
        if (!data.OnJob)
        {
            var name = settings.SharesCountry ? Countries.Name(country, english) : null;
            var roaming = name is null ? T("Conducción libre", "Free driving") : T($"Conduciendo por {name}", $"Driving through {name}");
            var headline = Template(settings.Features.RoamTemplate, data, settings, name);
            return new PresenceText(headline is null ? T("Explorando libremente", "Free roaming") : Limit(headline), Limit(string.Join(" · ", fields.Prepend(roaming))));
        }
        var template = Template(settings.Features.DeliveryTemplate, data, settings,
            settings.SharesCountry ? Countries.Name(country, english) : null);
        var stream = settings.Features.DiscordMode == "stream";
        var details = template ?? (stream ? null : fields.FirstOrDefault()) ?? T("Entrega en curso", "Delivery in progress");
        var state = template is null && !stream ? fields.Skip(1) : fields.AsEnumerable();
        var line = string.Join(" · ", state);
        return new PresenceText(Limit(details), Limit(line.Length == 0 ? DiscordIdentity.ActivityName : line));
    }

    private static readonly Regex Conditional = new(@"\{if:([^{}|]+)\}([^{}]*(?:\{(?!/?if\b)[^{}]+\}[^{}]*)*)\{/if\}", RegexOptions.IgnoreCase);
    private static readonly Regex Placeholder = new(@"\{([^{}|]+)(?:\|([^{}]*))?\}");
    private static readonly HashSet<string> Variables = new(StringComparer.OrdinalIgnoreCase)
        { "país", "country", "camión", "truck", "carga", "cargo", "destino", "destination" };

    internal static string[] UnknownVariables(string template) => Placeholder.Matches(template)
        .Select(match => match.Groups[1].Value)
        .Where(name => !name.Equals("/if", StringComparison.OrdinalIgnoreCase)
            && !Variables.Contains(name.StartsWith("if:", StringComparison.OrdinalIgnoreCase) ? name[3..] : name))
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    internal static string? Template(string? template, TelemetrySnapshot data, AppSettings settings, string? country)
    {
        if (string.IsNullOrWhiteSpace(template)) return null;
        var truck = string.Join(' ', new[] { data.Truck?.Brand, data.Truck?.Model }.Where(value => !string.IsNullOrWhiteSpace(value)));
        var cargo = settings.ShowCargo && data.OnJob ? data.Cargo : "";
        var destination = settings.ShowRoute && data.OnJob ? data.DestinationCity : "";
        var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["país"] = country ?? "", ["country"] = country ?? "", ["camión"] = truck, ["truck"] = truck,
            ["carga"] = cargo, ["cargo"] = cargo, ["destino"] = destination, ["destination"] = destination
        };
        var selected = Conditional.Replace(template, match =>
            variables.TryGetValue(match.Groups[1].Value, out var value) && !string.IsNullOrWhiteSpace(value) ? match.Groups[2].Value : "");
        var result = Placeholder.Replace(selected, match =>
            variables.TryGetValue(match.Groups[1].Value, out var value)
                ? string.IsNullOrWhiteSpace(value) ? match.Groups[2].Value : value : "").Trim();
        return result.Length < 2 ? null : result;
    }

    internal static PresenceText DescribePhase(PresenceText presence, TelemetrySnapshot? trip, string? manoeuvre, AppSettings settings)
    {
        if (trip is null || trip.Paused || settings.Features.DiscordMode is "private" or "stream" ||
            !settings.Features.Automation.DescribeActivity || settings.Features.UseCustomTemplates) return presence;
        var phase = (manoeuvre, trip is { OnJob: true, Coach: false, Signals.Loaded: false }, settings.DiscordLanguage == "en") switch
        {
            ("fuel", _, true) => "Refueling",
            ("fuel", _, false) => "Repostando",
            ("ferry", _, true) => "Taking a ferry",
            ("ferry", _, false) => "Viajando en ferry",
            ("train", _, true) => "Taking a train",
            ("train", _, false) => "Viajando en tren",
            ("rest", _, true) => "Resting",
            ("rest", _, false) => "Descansando",
            (_, true, true) => "Heading to pickup",
            (_, true, false) => "Rumbo a la recogida",
            _ => null
        };
        return phase is null ? presence : presence with { Details = phase, State = presence.Details };
    }

    internal static string Limit(string text)
    {
        if (Encoding.UTF8.GetByteCount(text) <= 128) return text;
        var result = new StringBuilder();
        var bytes = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (bytes + rune.Utf8SequenceLength > 125) break;
            result.Append(rune.ToString());
            bytes += rune.Utf8SequenceLength;
        }
        return result.Append('…').ToString();
    }
}
