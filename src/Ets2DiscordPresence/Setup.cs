using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Ets2DiscordPresence;

internal sealed record AppSettings(string GamePath = "", bool Sharing = true, bool ShowCargo = true,
    bool ShowRoute = true, bool ShowCity = true, bool ShowDistance = true,
    bool RouteFirst = false, bool Compact = false, string Language = "es", string DiscordLanguage = "es",
    string Theme = "night", bool GuideDismissed = false, bool ReaderDisabled = false,
    string? CityCatalog = null, string Profile = "custom", string[]? PresenceOrder = null,
    string[]? PanelOrder = null, string[]? HiddenPanels = null,
    string DriverProfile = "", string[]? Drivers = null, int TextPercent = 100, int RetentionDays = 0,
    int FuelThreshold = 0, int PrivacyShortcut = 0, bool ActivityImage = true, bool ActivityTimer = true, bool ShowArtwork = false, AppOptions? Options = null, bool PreviewUpdates = false, bool? ShowCountry = null,
    Dictionary<string, DriverEngineProfile>? DriverEngineProfiles = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public AppOptions Features => Options ?? new();

    [System.Text.Json.Serialization.JsonIgnore]
    public bool SharesCountry => ShowCountry ?? ShowCity;

    private static string SettingsPath => Path.Combine(LocalData.Folder, "settings.json");

    public static bool RecoveredSettings { get; private set; }

    public static AppSettings Load()
    {
        RecoveredSettings = false;
        if (Read(SettingsPath) is { } primary) return primary;
        if (!File.Exists(SettingsPath) || Read(SettingsPath + ".previous") is not { } previous)
            return new AppSettings(Language: "en", DiscordLanguage: "en");
        RecoveredSettings = true;
        return previous;
    }

    internal static AppSettings CreateDefaults(System.Globalization.CultureInfo culture)
    {
        var language = culture.TwoLetterISOLanguageName == "es" ? "es" : "en";
        return new AppSettings(Language: language, DiscordLanguage: language);
    }

    private static AppSettings? Read(string path)
    {
        try
        {
            return File.Exists(path) && JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) is { DriverProfile: not null } saved
                ? saved with { DriverProfile = saved.DriverProfile.Trim() } : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException) { return null; }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        var temporary = $"{SettingsPath}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            if (Read(SettingsPath) is not null)
                File.Replace(temporary, SettingsPath, SettingsPath + ".previous");
            else File.Move(temporary, SettingsPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}

internal static class SteamLocator
{
    public static string? FindGame()
    {
        using var user = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        using var machine = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
        var roots = new[] { user?.GetValue("SteamPath") as string, machine?.GetValue("InstallPath") as string,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam") };
        foreach (var root in roots.OfType<string>().Where(Path.IsPathFullyQualified).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (FindInSteam(root) is { } game) return game;
        }
        return null;
    }

    internal static string? FindInSteam(string root)
    {
        var libraries = new List<string> { root };
        var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
        if (File.Exists(vdf))
            libraries.AddRange(ReadVdf(vdf)
                .Where(pair => pair.Key == "path" || pair.Key.All(char.IsAsciiDigit))
                .Select(pair => pair.Value).Where(Path.IsPathFullyQualified));
        foreach (var library in libraries.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var steamapps = Path.Combine(library, "steamapps");
            var manifest = Path.Combine(steamapps, "appmanifest_227300.acf");
            var name = File.Exists(manifest) ? ReadVdf(manifest).FirstOrDefault(pair => pair.Key == "installdir").Value : null;
            if (!string.IsNullOrEmpty(name) && name == Path.GetFileName(name) && name is not ("." or ".."))
            {
                var candidate = Path.Combine(steamapps, "common", name);
                if (IsValidGamePath(candidate)) return candidate;
            }
            var game = Path.Combine(steamapps, "common", "Euro Truck Simulator 2");
            if (IsValidGamePath(game)) return game;
        }
        return null;
    }

    private static IEnumerable<KeyValuePair<string, string>> ReadVdf(string file)
    {
        if (new FileInfo(file).Length > 2_000_000) yield break;
        var input = File.ReadAllText(file);
        const string quotedPair = """
            (?m)^[ \t]*"((?:\\.|[^"\\\r\n])*)"[ \t]+"((?:\\.|[^"\\\r\n])*)"
            """;
        foreach (Match match in Regex.Matches(input, quotedPair, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)))
        {
            yield return new(match.Groups[1].Value.ToLowerInvariant(),
                match.Groups[2].Value.Replace(@"\\", @"\").Replace("\\\"", "\""));
        }
    }

    public static bool IsValidGamePath(string? path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(Path.Combine(path, "bin", "win_x64", "eurotrucks2.exe"));
}

internal static class PluginInstaller
{
    internal const string BundledVersion = "1.12.1";
    private const string InstalledName = "ets2-discord-telemetry.dll";
    private const string CoachName = "ets2-discord-coaches.dll";
    private const string CoachResource = "coach-telemetry.dll";

    public static void Maintain(string gamePath, bool remove)
    {
        if (!SteamLocator.IsValidGamePath(gamePath)) throw new IOException("ETS2 no está localizado.");
        var destination = Path.Combine(gamePath, "bin", "win_x64", "plugins", InstalledName);
        var coach = Path.Combine(Path.GetDirectoryName(destination)!, CoachName);
        if (remove)
        {
            VerifyOwned(destination, "rencloud-telemetry.dll");
            VerifyOwned(coach, CoachResource);
            if (File.Exists(destination)) File.Delete(destination);
            if (File.Exists(coach)) File.Delete(coach);
            return;
        }

        if (!File.Exists(destination))
        {
            Prepare(gamePath);
            return;
        }
        if (File.Exists(Path.Combine(Path.GetDirectoryName(destination)!, "scs-telemetry.dll")))
            throw new IOException("Se encontraron dos lectores. Conserva uno antes de reparar.");
        var coachAdded = EnsureCoach(Path.GetDirectoryName(destination)!);
        try
        {
            InstallVerified(destination, "rencloud-telemetry.dll", replace: true);
        }
        catch
        {
            if (coachAdded) File.Delete(coach);
            throw;
        }
    }

    public static bool Prepare(string gamePath)
    {
        if (!SteamLocator.IsValidGamePath(gamePath)) throw new InvalidOperationException("Selecciona la carpeta correcta de ETS2.");
        var directory = Path.Combine(gamePath, "bin", "win_x64", "plugins");
        var destination = Path.Combine(directory, InstalledName);
        using var source = AppResources.Open("rencloud-telemetry.dll");
        var expected = SHA256.HashData(source);
        source.Position = 0;
        var compatibleFound = false;
        foreach (var existing in new[] { destination, Path.Combine(directory, "scs-telemetry.dll") })
        {
            if (!File.Exists(existing)) continue;
            using var file = File.OpenRead(existing);
            if (!SHA256.HashData(file).AsSpan().SequenceEqual(expected))
                throw new IOException($"Lector incompatible: {Path.GetFileName(existing)}. Cierra ETS2, mueve ese archivo fuera de plugins si ya no lo usas y vuelve a abrir esta app.");
            if (compatibleFound)
                throw new IOException("Hay dos lectores de ETS2. Cierra el juego, conserva solo uno y pulsa Reintentar preparación.");
            compatibleFound = true;
        }
        if (compatibleFound) return EnsureCoach(directory);

        Directory.CreateDirectory(directory);
        var installed = false;
        try
        {
            InstallVerified(destination, "rencloud-telemetry.dll", replace: false);
            installed = true;
            EnsureCoach(directory);
            return true;
        }
        catch
        {
            if (installed) File.Delete(destination);
            throw;
        }
    }

    internal static void VerifyOwned(string path, string resource, bool required = false)
    {
        if (!required && !File.Exists(path)) return;
        using var installed = File.OpenRead(path);
        using var embedded = AppResources.Open(resource);
        if (!SHA256.HashData(installed).AsSpan().SequenceEqual(SHA256.HashData(embedded)))
            throw new IOException($"El complemento {Path.GetFileName(path)} cambió. Revísalo antes de continuar.");
    }

    private static bool EnsureCoach(string directory)
    {
        var target = Path.Combine(directory, CoachName);
        if (File.Exists(target))
        {
            VerifyOwned(target, CoachResource);
            return false;
        }
        InstallVerified(target, CoachResource, replace: false);
        return true;
    }

    private static void InstallVerified(string target, string resource, bool replace)
    {
        var temporary = $"{target}.{Guid.NewGuid():N}.tmp";
        var previous = $"{target}.previous";
        var activated = false;
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            using (var embedded = AppResources.Open(resource))
                embedded.CopyTo(output);
            VerifyOwned(temporary, resource, required: true);
            if (replace) File.Replace(temporary, target, previous);
            else File.Move(temporary, target);
            activated = true;
            VerifyOwned(target, resource, required: true);
        }
        catch
        {
            if (activated)
            {
                if (replace && File.Exists(previous)) File.Move(previous, target, overwrite: true);
                else File.Delete(target);
            }
            throw;
        }
        finally { File.Delete(temporary); }
    }
}

internal static class AppResources
{
    public static Stream Open(string name) =>
        typeof(AppResources).Assembly.GetManifestResourceStream(name)
        ?? throw new InvalidDataException($"Falta el recurso {name}.");
}
