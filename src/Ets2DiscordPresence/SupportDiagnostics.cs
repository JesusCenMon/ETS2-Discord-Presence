using System.Diagnostics;

namespace Ets2DiscordPresence;

internal static class SupportDiagnostics
{
    public static object Create()
    {
        var settings = AppSettings.Load();
        var path = FindGame(settings);
        var running = Running("eurotrucks2");
        using var reader = new TelemetryReader();
        uint? revision = null;
        var available = running && !settings.ReaderDisabled && reader.TryRead(out _, out _, out revision);
        var plugins = path is null ? null : Path.Combine(path, "bin", "win_x64", "plugins");
        var own = InspectPlugin(plugins, "ets2-discord-telemetry.dll", "rencloud-telemetry.dll");
        var external = InspectPlugin(plugins, "scs-telemetry.dll", "rencloud-telemetry.dll");
        return new
        {
            SchemaVersion = 1,
            AppVersion = DesktopServices.Version.ToString(3),
            Game = new { Installed = path is not null, Running = running },
            Plugin = new { Version = PluginInstaller.BundledVersion, ExpectedRevision = TelemetryReader.ExpectedRevision,
                DetectedRevision = revision, Available = available, Enabled = !settings.ReaderDisabled,
                InstalledReader = own, OtherReader = external,
                Conflict = own != "missing" && external != "missing",
                Coach = InspectPlugin(plugins, "ets2-discord-coaches.dll", "coach-telemetry.dll") },
            Discord = new { Running = Running("Discord") || Running("DiscordCanary") || Running("DiscordPTB"),
                IpcPresent = DiscordPipeExists(), SharingEnabled = settings.Sharing },
            Storage = new { Writable = StartupDiagnostics.CanWriteData(), Portable = LocalData.IsPortable }
        };
    }

    public static string? FindGame(AppSettings settings)
    {
        try { return SteamLocator.IsValidGamePath(settings.GamePath) ? settings.GamePath : SteamLocator.FindGame(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException)
        {
            return null;
        }
    }

    public static bool Running(string name)
    {
        var processes = Process.GetProcessesByName(name);
        try { return processes.Length > 0; }
        finally { foreach (var process in processes) process.Dispose(); }
    }

    private static string InspectPlugin(string? directory, string name, string resource)
    {
        if (directory is null) return "missing";
        var path = Path.Combine(directory, name);
        if (!File.Exists(path)) return "missing";
        try { PluginInstaller.VerifyOwned(path, resource, required: true); return "verified"; }
        catch (IOException) { return "unverified"; }
        catch (UnauthorizedAccessException) { return "access-denied"; }
    }

    private static bool DiscordPipeExists()
    {
        try
        {
            return Directory.EnumerateFiles(@"\\.\pipe\", "discord-ipc-*", SearchOption.TopDirectoryOnly).Any();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return false; }
    }
}
