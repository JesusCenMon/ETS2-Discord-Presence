namespace Ets2DiscordPresence;

internal sealed partial class MainForm
{
    private SessionReport? sessionReport;

    private void TrackSessionProcess(int? process, DateTimeOffset utc, long now)
    {
        if (!preferences.Features.Automation.SessionReports)
        {
            sessionReport = null;
            return;
        }
        if (sessionReport is { } finished && finished.ProcessId != process)
        {
            try { finished.Save(LocalData.Folder, utc, now); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                settingsError = L("No se pudo guardar el resumen de la sesión.", "Could not save the session report.");
            }
            sessionReport = null;
        }
        if (process.HasValue) sessionReport ??= new(process.Value, utc, now);
    }

    private void StartLocalEngine()
    {
        var stopping = lifetime.Token;
        _ = Task.Run(() => LocalEnginePipe.ServeAsync((request, cancellation) => RunOnUiAsync(() =>
        {
            cancellation.ThrowIfCancellationRequested();
            return ExecuteLocalCommand(request);
        }), stopping));
    }

    private LocalEnginePipe.Response ExecuteLocalCommand(LocalEnginePipe.Request request) => request.Action switch
    {
        "status" => GetEngineStatus(),
        "save-clip" => SaveRollingClip(request.Seconds),
        "mark" => AddCustomMarker(request.Marker),
        "pause-next-job" => PauseUntilNextJob(),
        _ => new(false, "unknown-action")
    };

    private LocalEnginePipe.Response PauseUntilNextJob()
    {
        demoUntil = null;
        pauseUntil = null;
        pauseUntilNextJob = true;
        pauseJob = JourneyIdentity.Freight(liveSnapshot) ?? (activityKey is { } key && key != "free"
            && !key.StartsWith("coach|", StringComparison.Ordinal) ? key : null);
        publishImmediately = true;
        RefreshPresence();
        return new(true);
    }

    private LocalEnginePipe.Response AddCustomMarker(string? text)
    {
        if (recording is null || recordingPaused || liveSnapshot is null) return new(false, "no-active-recording");
        if (string.IsNullOrWhiteSpace(text) || text.Length > 100 || text.Any(char.IsControl)) return new(false, "invalid-marker");
        var before = recordingFrames;
        AppendFrame(liveSnapshot, Environment.TickCount64, text.Trim());
        return new(recording is not null && recordingFrames > before, recording is null ? "could-not-write-recording" : null);
    }

    private LocalEnginePipe.Response SaveRollingClip(int seconds)
    {
        var bufferSeconds = Math.Clamp(preferences.Features.Automation.BufferSeconds, 0, 900);
        if (seconds <= 0 || seconds > bufferSeconds) return new(false, "buffer-window-unavailable");
        var now = Environment.TickCount64;
        if (rollingRecording.Slice(now, seconds) is not { } clip) return new(false, "buffer-empty");
        var limit = preferences.Features.RecordingLimitMb;
        var directory = LocalData.Recordings;
        var newFile = Path.Combine(directory, $"ETS2-clip-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.jsonl.gz");
        var temp = $"{newFile}.{Guid.NewGuid():N}.tmp";
        Directory.CreateDirectory(directory);
        try
        {
            TelemetryReplay.Save(temp, clip.Frames, DateTimeOffset.UtcNow.AddMilliseconds(clip.Start - now), compressed: true);
            if (limit > 0 && LocalData.RecordingBytes(recordingPath) + (recording?.BaseStream.Length ?? 0) + new FileInfo(temp).Length
                > limit * 1024L * 1024L)
                return new(false, "recordings-quota-exceeded");
            File.Move(temp, newFile);
            nextQuotaCheck = 0;
            return new(true, Data: new { File = Path.GetFileName(newFile), Frames = clip.Frames.Length });
        }
        finally { File.Delete(temp); }
    }

    private LocalEnginePipe.Response GetEngineStatus()
    {
        var options = preferences.Features.Automation;
        if (!options.LocalReadApi) return new(false, "local-read-api-disabled");
        var utc = DateTimeOffset.UtcNow;
        var visible = !(demoUntil > utc);
        var fresh = gameRunning && visible && !replayOpen && Environment.TickCount64 - lastFrameAt <= 6000
            && !preferences.ReaderDisabled && preferences.Sharing && !PublishingPaused(utc) && !privateForSession && !(privateUntil > utc)
            && preferences.Features.DiscordMode != "private";
        var trip = fresh ? liveSnapshot : null;
        var route = options.LocalReadRoute && !privateDestination && !preferences.Features.HideDeliveryLocation;
        return new(true, Data: new
        {
            Version = 1, GameRunning = gameRunning, Telemetry = trip is not null, DiscordConnected = discordReady,
            Paused = trip?.Paused, Kind = trip is null ? null : trip.Coach ? "coach" : trip.OnJob ? "delivery" : "free",
            Destination = route && trip?.OnJob == true ? trip.DestinationCity : null,
            RemainingKm = route ? trip?.RemainingKm : null,
            EstimatedLate = route ? trip?.EstimatedLate : null,
            SpeedKph = options.LocalReadSpeed && trip?.Signals is { } signals ? Math.Abs(signals.Speed) * 3.6 : (double?)null,
            FuelPercent = options.LocalReadFuel ? trip?.Truck?.FuelPercent : null
        });
    }
}
