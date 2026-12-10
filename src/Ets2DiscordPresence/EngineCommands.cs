using System.Globalization;
using System.Text.Json;

namespace Ets2DiscordPresence;

internal static class EngineCommands
{
    private static readonly JsonSerializerOptions OutputOptions = new() { WriteIndented = true };

    public static int Run(string[] args)
    {
        string? output = null;
        try
        {
            if (args is [.. var command, "--output", var outputPath])
            {
                args = command;
                output = Path.GetFullPath(outputPath);
            }
            switch (args)
            {
                case ["status"]:
                case ["pause-next-job"]:
                    return Live(new(args[0]), output);
                case ["save-clip", var window] when int.TryParse(window, out var seconds):
                    return Live(new("save-clip", seconds), output);
                case ["mark", var marker]:
                    return Live(new("mark", Marker: marker), output);
                case ["configure", var settingsFile]:
                    return WithExclusiveData(output, () =>
                    {
                        using var file = File.OpenRead(settingsFile);
                        if (file.Length > 64_000) throw new InvalidDataException("Engine settings exceed the allowed size.");
                        var engine = JsonSerializer.Deserialize<EngineOptions>(file,
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                            ?? throw new InvalidDataException("Engine settings are empty.");
                        var preferences = AppSettings.Load();
                        (preferences with { Options = preferences.Features with { Engine = engine } }).Save();
                        return new { Configured = true };
                    });
                case ["journal-export", var target]:
                    SaveDocument(Path.GetFullPath(target), ReadJournal());
                    return Report(output, new { Ok = true });
                case ["journal-import", var source]:
                    return WithExclusiveData(output, () =>
                    {
                        var incoming = TripJournal.ReadData(source, limitForImport: true);
                        var journal = new TripJournal(JournalPath());
                        var (added, merged) = journal.Import(incoming.Entries);
                        return new { Added = added, Merged = merged };
                    });
                case ["journal-stats", var start, var end]:
                    var from = DateOnly.ParseExact(start, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    var to = DateOnly.ParseExact(end, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    return Report(output, JournalStatistics.Compare(ReadJournal().Entries, from, to));
                case ["recording-trim", var recording, var destination, var first, var last]:
                    return ExportRecording(output, recording, destination, frames =>
                        TelemetryReplay.Trim(frames, long.Parse(first, CultureInfo.InvariantCulture), long.Parse(last, CultureInfo.InvariantCulture)));
                case ["recording-anonymize", var recording, var destination]:
                    return ExportRecording(output, recording, destination, RecordingExport.WithoutPersonalData);
                case ["recording-geojson", var recording, var destination]:
                    RequireDifferentFiles(recording, destination);
                    RequireExtension(destination, ".geojson");
                    RecordingExport.GeoJson(destination, TelemetryReplay.Read(recording));
                    return Report(output, new { Ok = true });
                case ["backup-restore", var backup, var group] when group is "settings" or "trips" or "recording" or "catalog":
                    return WithExclusiveData(output, () =>
                    {
                        var rollback = Path.Combine(LocalData.Folder, "backups", $"Antes-de-restaurar-{Guid.NewGuid():N}.ets2backup");
                        LocalData.Restore(backup, categories: new HashSet<string> { group }, snapshot: rollback);
                        return new { Restored = group };
                    });
                case ["repair-reader"]:
                    return WithExclusiveData(output, () =>
                    {
                        if (SupportDiagnostics.Running("eurotrucks2")) throw new InvalidOperationException("Close ETS2 first.");
                        var game = SupportDiagnostics.FindGame(AppSettings.Load()) ?? throw new IOException("ETS2 was not found.");
                        PluginInstaller.Maintain(game, remove: false);
                        return new { Repaired = true };
                    });
                case ["diagnostics"]:
                    return Report(output, SupportDiagnostics.Create());
                default:
                    return Report(output, new { Error = "invalid-command-or-arguments" }, 2);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or FormatException
            or ArgumentException or InvalidOperationException or OverflowException or OperationCanceledException or JsonException or TimeoutException)
        {
            try { return Report(output, new { Error = ex is OperationCanceledException or TimeoutException ? "app-unavailable" : ex.GetType().Name }, 1); }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException) { return 1; }
        }
    }

    private static int Live(LocalEnginePipe.Request request, string? output)
    {
        var response = LocalEnginePipe.SendAsync(request).GetAwaiter().GetResult();
        return Report(output, response, response.Ok ? 0 : 1);
    }

    private static int WithExclusiveData(string? output, Func<object> operation)
    {
        using var instance = new Mutex(false, Program.InstanceMutex);
        var acquired = false;
        try
        {
            try { acquired = instance.WaitOne(0); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) return Report(output, new { Error = "close-the-app-first" }, 1);
            LocalData.RecoverInterruptedRestore();
            return Report(output, operation());
        }
        finally { if (acquired) instance.ReleaseMutex(); }
    }

    private static string JournalPath() => LocalData.JournalPath(AppSettings.Load().DriverProfile);

    private static JournalData ReadJournal()
    {
        var path = JournalPath();
        return File.Exists(path) ? TripJournal.ReadData(path) with { Pending = [] } : new([], [], []);
    }

    private static int ExportRecording(string? output, string source, string destination,
        Func<IReadOnlyList<RecordedFrame>, IEnumerable<RecordedFrame>> export)
    {
        RequireDifferentFiles(source, destination);
        if (!destination.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase) &&
            !destination.EndsWith(".jsonl.gz", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Recording outputs require a .jsonl or .jsonl.gz extension.");
        TelemetryReplay.Save(destination, export(TelemetryReplay.Read(source)));
        return Report(output, new { Ok = true });
    }

    private static void RequireDifferentFiles(string source, string destination)
    {
        if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Source and destination must differ.");
    }

    private static void RequireExtension(string file, string extension)
    {
        if (!file.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Invalid extension.");
    }

    private static int Report(string? output, object data, int result = 0)
    {
        if (output is null) Console.WriteLine(JsonSerializer.Serialize(data, OutputOptions));
        else SaveDocument(output, data);
        return result;
    }

    private static void SaveDocument(string output, object data)
    {
        RequireExtension(output, ".json");
        var relative = Path.GetRelativePath(LocalData.Folder, Path.GetFullPath(output));
        if (!Path.IsPathFullyQualified(relative) && relative != ".." &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException("Use an export path outside the app data directory.");
        LocalData.WriteFile(output, stream => JsonSerializer.Serialize(stream, data, OutputOptions));
    }
}
