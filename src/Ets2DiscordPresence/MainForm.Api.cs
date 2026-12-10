using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ets2DiscordPresence;

internal sealed partial class MainForm
{
    private static readonly Regex DiscordCountryAssetPattern = new(@"^(country|coach)-([a-z]{2}-(en|es)\.jpg)$", RegexOptions.Compiled);
    private int toastSequence;
    private string? lastBroadcastToast;
    private bool? startsWithWindowsCached;
    private string? cachedLatestReaderVersion;
    private readonly SemaphoreSlim apiReplayGate = new(1, 1);
    private readonly object recordingMetadataLock = new();
    private readonly Dictionary<string, (long Bytes, DateTime Modified, TelemetryReplay.RecordingMetadata? Value)> recordingMetadata
        = new(StringComparer.OrdinalIgnoreCase);

    private (string Folder, long Revision, long Expires, object Value)? themeItemsCache;

    private object GetThemeItems()
    {
        var themesDir = Path.Combine(LocalData.Folder, "cache", "themes");
        var revision = ThemeCatalog.CacheRevision;
        var now = Environment.TickCount64;
        if (themeItemsCache is { } cached && cached.Folder == themesDir
            && cached.Revision == revision && now < cached.Expires)
            return cached.Value;

        var themeItems = ThemeCatalog.All.Select(t => new
        {
            id = t.Id,
            badge = t.Badge,
            nameEn = t.NameEn,
            nameEs = t.NameEs,
            tagEn = t.TagEn,
            tagEs = t.TagEs,
            descEn = t.DescEn,
            descEs = t.DescEs,
            accent = t.Accent,
            warm = t.Warm,
            tintRgb = t.TintRgb,
            isDefault = t.IsDefault,
            cached = ThemeCatalog.IsArtworkCached(t.Id, themesDir)
        }).ToArray();

        themeItemsCache = (themesDir, revision, now + 10_000, themeItems);
        return themeItems;
    }

    private static string BackupStatusFile => Path.Combine(LocalData.Folder, "last-backup.txt");
    private long backupRevision;
    private (long Revision, long Expires, DateTimeOffset? Timestamp)? lastBackupCache;

    private DateTimeOffset? LastBackup()
    {
        var now = Environment.TickCount64;
        var revision = Interlocked.Read(ref backupRevision);
        if (lastBackupCache is { } cached && revision == cached.Revision && now < cached.Expires)
            return cached.Timestamp;
        DateTimeOffset? timestamp = null;
        try
        {
            if (File.Exists(BackupStatusFile) && DateTimeOffset.TryParse(File.ReadAllText(BackupStatusFile), out var date))
                timestamp = date;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        lastBackupCache = (revision, now + 10_000, timestamp);
        return timestamp;
    }

    private Task<T> RunOnUiAsync<T>(Func<T> func)
    {
        if (IsDisposed || !IsHandleCreated) return Task.FromCanceled<T>(new CancellationToken(true));
        var cancellation = lifetime.Token;
        if (cancellation.IsCancellationRequested) return Task.FromCanceled<T>(cancellation);
        if (!InvokeRequired) return Task.FromResult(func());
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            BeginInvoke(() =>
            {
                if (IsDisposed || cancellation.IsCancellationRequested) { tcs.TrySetCanceled(); return; }
                try { tcs.TrySetResult(func()); }
                catch (Exception ex) { tcs.TrySetException(ex); }
            });
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
        {
            tcs.TrySetCanceled();
        }
        return tcs.Task.WaitAsync(cancellation);
    }

    private Task RunOnUiAsync(Action action) => RunOnUiAsync(() => { action(); return true; });

    private string GetLatestStateJson()
    {
        lock (stateLock) return latestStateJson ?? "{}";
    }

    private void BroadcastState() => uiServer?.BroadcastState();

    private void UpdateLatestSnapshot(
        TelemetrySnapshot? trip,
        PresenceText? presence,
        bool running,
        bool ready,
        bool sharing,
        bool demoActive,
        string? displayedCity,
        string? country,
        GameScreen? gameScreen,
        bool coachArtwork)
    {
        using var measurement = EngineMetrics.Measure(EngineMetrics.SnapshotTime);
        startsWithWindowsCached ??= SafeStartsWithWindows();
        var utcNow = DateTimeOffset.UtcNow;
        var pauseRemaining = pauseUntil is { } until && until > utcNow
            ? Math.Max(0, (int)Math.Ceiling((until - utcNow).TotalSeconds)) : 0;

        string? toastMsg = null;
        int toastSeq = toastSequence;
        lock (toastQueue)
        {
            if (toastQueue.Count > 0)
            {
                var latest = toastQueue[^1];
                if (latest != lastBroadcastToast)
                {
                    lastBroadcastToast = latest;
                    toastSequence++;
                }
                toastMsg = latest;
                toastSeq = toastSequence;
            }
        }

        var entries = journal.Entries;
        var (totalKm, totalSeconds, weekKm, monthKm, monthDeliveries, totalFuel, totalRevenue,
            deliveredCount, coachCount, freeCount, cancelledCount, countriesCount) = GetJournalTotals(DateTime.Now);

        var feat = preferences.Features;
        var themeId = ThemeCatalog.Normalize(feat.DlcTheme);
        var themeItems = GetThemeItems();

        var localArtwork = DiscordArtUrl(presence?.Image, coachArtwork, preferences.DiscordLanguage == "en",
            preferences.SharesCountry ? country : null);

        var discordStatus = feat.DiscordMode == "private" ? "paused"
            : !sharing ? "paused"
            : ready ? "connected"
            : discordWasReady ? "reconnecting"
            : "waiting";

        var phaseTemplates = (feat.PhaseTemplates is { Length: 4 } custom
            ? custom
            : PresenceFormatter.DefaultTemplates(preferences.DiscordLanguage == "en"))
            .Select(p => new { first = p.First, second = p.Second }).ToArray();

        var payload = new
        {
            version = DesktopServices.Version.ToString(3),
            language = English ? "en" : "es",
            discordLanguage = preferences.DiscordLanguage == "en" ? "en" : "es",
            settings = new
            {
                sharing = preferences.Sharing,
                showCargo = preferences.ShowCargo,
                showRoute = preferences.ShowRoute,
                showCity = preferences.ShowCity,
                showCountry = preferences.SharesCountry,
                showDistance = preferences.ShowDistance,
                routeFirst = preferences.RouteFirst,
                compact = preferences.Compact,
                activityImage = preferences.ActivityImage,
                activityTimer = preferences.ActivityTimer,
                previewUpdates = preferences.PreviewUpdates,
                readerDisabled = preferences.ReaderDisabled,
                driverProfile = preferences.DriverProfile,
                drivers = (preferences.Drivers ?? []).Where(d => !string.IsNullOrWhiteSpace(d)).Distinct(StringComparer.OrdinalIgnoreCase).Order().ToArray(),
                cityCatalog = activeCatalog ?? "",
                retentionDays = preferences.RetentionDays,
                fuelThreshold = preferences.FuelThreshold,
                privacyShortcut = preferences.PrivacyShortcut,
                discordMode = feat.DiscordMode,
                dlcTheme = themeId,
                accentPreset = feat.AccentPreset,
                miles = feat.Miles,
                clock12 = feat.Clock12,
                closeToTray = feat.CloseToTray,
                startsWithWindows = startsWithWindowsCached.Value,
                lowPower = feat.LowPower,
                sessionTimer = feat.SessionTimer,
                autoRecord = feat.AutoRecord,
                recordingLimitMb = feat.RecordingLimitMb,
                hideRoamingLocation = feat.HideRoamingLocation,
                hideDeliveryLocation = feat.HideDeliveryLocation,
                pauseShortcut = feat.PauseShortcut,
                journalFreeDrive = feat.JournalFreeDrive,
                recognizeMap = feat.RecognizeMap ?? feat.RecognizeGameScreens,
                recognizePhoto = feat.RecognizePhoto ?? feat.RecognizeGameScreens,
                alertMode = feat.AlertMode,
                restNotice = feat.RestNotice,
                reconnectNotice = feat.ReconnectNotice,
                reduceMotion = feat.ReduceMotion,
                highContrast = feat.HighContrast,
                presenceOrder = PresenceFormatter.Order(preferences),
                monthlyGoal = feat.MonthlyGoal,
                goalDeliveries = feat.GoalDeliveries,
                useCustomTemplates = feat.UseCustomTemplates,
                phaseTemplates,
                obs = new
                {
                    browser = feat.ObsBrowser,
                    url = overlay?.Url ?? "",
                    waiting = feat.ObsWaiting ?? "",
                    route = feat.ObsRoute,
                    distance = feat.ObsDistance,
                    position = feat.ObsPosition,
                    size = feat.ObsSize,
                    font = feat.ObsFont,
                    opacity = feat.ObsOpacity,
                    radius = feat.ObsRadius
                },
                backupFolder = feat.BackupFolder ?? "",
                backupIntervalDays = feat.BackupIntervalDays,
                backupKeep = feat.BackupKeep
            },
            runtime = new
            {
                gameRunning = running,
                gamePhaseLabel = CurrentGamePhaseLabel(),
                paused = !sharing,
                pauseRemainingSec = pauseRemaining,
                privateDestination,
                discreet = feat.DiscordMode == "private",
                demoActive,
                demoScenario,
                replayOpen,
                recordingActive = recording is not null,
                recordingPaused,
                recordingFrames,
                recordingDurationSec = recording is null ? 0 : (int)Math.Max(0, (Environment.TickCount64 - recordingStarted) / 1000),
                recordingFile = recordingPath is null ? null : Path.GetFileName(recordingPath),
                gameScreen = gameScreen?.ToString()?.ToLowerInvariant(),
                selectedGameScreen = selectedGameScreen?.ToString()?.ToLowerInvariant(),
                screenDiagnostic = ScreenDiagnostic(),
                gamePath = gamePath ?? "",
                gamePrepared,
                canLocateGame,
                restartNeeded,
                setupError,
                readerError,
                settingsError,
                quotaWarning,
                lastRevision,
                expectedRevision = TelemetryReader.ExpectedRevision,
                bundledReaderVersion = PluginInstaller.BundledVersion,
                latestReaderVersion = cachedLatestReaderVersion,
                portable = LocalData.IsPortable,
                dataFolder = LocalData.Folder,
                ocrAvailable = GameScreenReader.HasRecognitionLanguage,
                lastBackup = LastBackup()?.ToString("O"),
                toast = toastMsg is null ? null : new { seq = toastSeq, message = toastMsg }
            },
            discord = new
            {
                ready,
                wasReady = discordWasReady,
                confirmed = discordConfirmed,
                status = discordStatus,
                statusLabel = CurrentDiscordStatusLabel(),
                error = lastDiscordError,
                lastConnection = lastDiscordConnection,
                lastPublication = lastDiscordPublication,
                lastAcknowledgement = lastDiscordAcknowledgement
            },
            telemetry = trip is null ? null : new
            {
                onJob = trip.OnJob,
                paused = trip.Paused,
                coach = trip.Coach,
                cargo = trip.Cargo,
                origin = trip.SourceCity,
                destination = trip.DestinationCity,
                x = Math.Round(trip.X, 1),
                z = Math.Round(trip.Z, 1),
                city = displayedCity,
                country,
                countryName = Countries.Name(country, English),
                remainingKm = trip.RemainingKm is { } rem ? Math.Round(rem, 1) : (double?)null,
                plannedKm = trip.PlannedDistanceKm,
                progress = trip.Progress,
                arrivalTime = trip.ArrivalTime,
                speedKph = trip.Signals is { Speed: var spd } && float.IsFinite(spd) ? Math.Round(Math.Abs(spd) * 3.6, 0) : (double?)null,
                fuelLitres = trip.Truck?.Litres is { } fl ? Math.Round(fl, 0) : (double?)null,
                fuelCapacity = trip.Truck?.Capacity is { } fc ? Math.Round(fc, 0) : (double?)null,
                fuelPercent = trip.Truck?.FuelPercent is { } fp ? Math.Round(fp, 0) : (double?)null,
                truck = trip.Truck is { } tk ? $"{tk.Brand} {tk.Model}".Trim() : "",
                restMinutes = trip.Signals?.RestMinutes,
                revenue = trip.Signals?.Revenue,
                ferry = trip.Signals?.Ferry ?? false,
                refueling = trip.Signals?.Refueling ?? false,
                routeRecalculated,
                etaDeltaMinutes = etaDeltaMinutes is { } delta ? Math.Round(delta, 0) : (double?)null,
                liveMeasurements = journal.LiveMeasurements
            },
            presence = new
            {
                details = presence?.Details ?? "",
                state = presence?.State ?? "",
                activityName = DiscordIdentity.ActivityName,
                imageUrl = localArtwork,
                startedEpoch = presence?.Started is { } st ? new DateTimeOffset(DateTime.SpecifyKind(st, DateTimeKind.Utc)).ToUnixTimeSeconds() : (long?)null
            },
            themes = themeItems,
            update = new
            {
                available = availableUpdate is not null,
                version = availableUpdate?.Version.ToString(3),
                verified = availableUpdate?.Sha256 is not null,
                downloading = updateDownloading,
                progress = updateProgressPercent,
                checkedAt = updateCheckedAt?.ToString("O"),
                failed = updateCheckFailed
            },
            summary = new
            {
                totalTrips = entries.Count,
                deliveredCount,
                coachCount,
                freeCount,
                cancelledCount,
                totalKm = Math.Round(totalKm, 1),
                totalHours = Math.Round(totalSeconds / 3600d, 1),
                weekKm = Math.Round(weekKm, 1),
                monthKm = Math.Round(monthKm, 1),
                monthDeliveries,
                totalFuelLitres = Math.Round(totalFuel, 0),
                totalRevenue,
                countriesCount,
                completedTrip = completedTrip is null ? null : MapTripEntry(completedTrip)
            }
        };

        var json = UiServer.SerializeJson(payload);
        lock (stateLock) latestStateJson = json;
    }

    private static string DiscordArtUrl(string? imageUri, bool coach, bool english, string? country)
    {
        if (DiscordIdentity.CountryArtworkResource(imageUri) is { } res)
        {
            if (res == "truck-art.jpg") return "/api/discord-art/truck.jpg";
            if (res == "coach-art.coach.jpg") return "/api/discord-art/coach.jpg";
            if (res.StartsWith("country-art.", StringComparison.Ordinal))
                return "/api/discord-art/country-" + res["country-art.".Length..];
            if (res.StartsWith("coach-art.", StringComparison.Ordinal))
                return "/api/discord-art/coach-" + res["coach-art.".Length..];
        }
        return coach ? "/api/discord-art/coach.jpg" : "/api/discord-art/truck.jpg";
    }

    private static object MapTripEntry(TripEntry e) => new
    {
        id = e.Id,
        origin = e.Origin,
        destination = e.Destination,
        cargo = e.Cargo,
        started = e.Started,
        finished = e.Finished,
        result = e.Result,
        km = Math.Round(e.Km, 1),
        drivingSeconds = Math.Round(e.DrivingSeconds, 0),
        notes = e.Notes,
        tags = e.Tags,
        favorite = e.Favorite,
        truck = e.Truck,
        fuelLitres = Math.Round(e.FuelLitres, 1),
        recording = e.Recording,
        deletedAt = e.DeletedAt,
        onTime = e.OnTime,
        stops = e.Stops,
        journeyType = e.JourneyType ?? "delivery",
        revenue = e.Revenue,
        countries = e.Measurements?.Countries ?? []
    };

    private static bool SafeStartsWithWindows()
    {
        try { return DesktopServices.StartsWithWindows(); }
        catch { return false; }
    }

    private async Task<UiServer.HttpResponseData> HandleApiRequestAsync(string method, string pathAndQuery, string body)
    {
        var split = pathAndQuery.IndexOf('?');
        var path = split >= 0 ? pathAndQuery[..split] : pathAndQuery;
        var query = split >= 0 ? ParseQuery(pathAndQuery[(split + 1)..]) : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (method == "GET" && path.StartsWith("/api/theme-art/", StringComparison.Ordinal))
        {
            var id = Uri.UnescapeDataString(path["/api/theme-art/".Length..]);
            var (bytes, mime) = await ThemeCatalog.GetArtworkAsync(id, cancellationToken: lifetime.Token).ConfigureAwait(false);
            return new UiServer.HttpResponseData(200, mime, bytes,
                new Dictionary<string, string> { ["Cache-Control"] = "private, no-store" });
        }

        if (method == "GET" && path.StartsWith("/api/discord-art/", StringComparison.Ordinal))
        {
            var name = Uri.UnescapeDataString(path["/api/discord-art/".Length..]);
            string? resource = name switch
            {
                "logo.png" => "logo.png",
                "truck.jpg" => "truck-art.jpg",
                "coach.jpg" => "coach-art.coach.jpg",
                _ => null
            };
            var contentType = name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
            if (resource is null)
            {
                var match = DiscordCountryAssetPattern.Match(name);
                if (!match.Success) return UiServer.Json(404, new { error = "Not found" });
                resource = match.Groups[1].Value == "coach"
                    ? "coach-art." + match.Groups[2].Value
                    : "country-art." + match.Groups[2].Value;
            }
            try
            {
                using var stream = AppResources.Open(resource);
                using var copy = new MemoryStream();
                stream.CopyTo(copy);
                return new UiServer.HttpResponseData(200, contentType, copy.ToArray(),
                    new Dictionary<string, string> { ["Cache-Control"] = "public, max-age=86400" });
            }
            catch
            {
                using var fallback = AppResources.Open("truck-art.jpg");
                using var copy = new MemoryStream();
                fallback.CopyTo(copy);
                return new UiServer.HttpResponseData(200, "image/jpeg", copy.ToArray());
            }
        }

        if (method == "GET" && path == "/api/map/cities")
        {
            var data = await RunOnUiAsync(() =>
                cities.Cities.Select(c => new object?[] { c.Name, Math.Round(c.X, 0), Math.Round(c.Z, 0), c.Country }).ToArray()).ConfigureAwait(false);
            return UiServer.Json(200, new { cities = data });
        }

        if (method == "POST" && path == "/api/config")
            return await HandleConfigAsync(body).ConfigureAwait(false);

        if (method == "POST" && path == "/api/action")
            return await HandleActionAsync(body).ConfigureAwait(false);

        if (method == "POST" && path == "/api/preview")
            return await HandlePreviewAsync(body).ConfigureAwait(false);

        if (path == "/api/journal")
            return method == "GET"
                ? await HandleJournalGetAsync(query).ConfigureAwait(false)
                : await HandleJournalPostAsync(body).ConfigureAwait(false);

        if (path == "/api/replays")
            return method == "GET"
                ? await HandleReplaysGetListAsync().ConfigureAwait(false)
                : await HandleReplaysPostAsync(body).ConfigureAwait(false);

        if (method == "GET" && path == "/api/replays/load")
            return await HandleReplayLoadAsync(query).ConfigureAwait(false);

        if (path == "/api/diagnostics")
            return await HandleDiagnosticsAsync().ConfigureAwait(false);

        return UiServer.Json(404, new { error = "Unknown endpoint" });
    }

    private async Task<UiServer.HttpResponseData> HandleConfigAsync(string body)
    {
        using var doc = ParseJsonBody(body);
        if (doc is null) return UiServer.Json(400, new { error = "Invalid JSON" });
        var root = doc.RootElement;
        var selectedTheme = TryString(root, "dlcTheme", out var theme) ? ThemeCatalog.Normalize(theme) : null;
        if (selectedTheme is not null)
            await ThemeCatalog.GetArtworkAsync(selectedTheme, cancellationToken: lifetime.Token, allowDownload: true).ConfigureAwait(false);
        string? themeSaveError = null;

        await RunOnUiAsync(() =>
        {
            var cur = preferences;
            var opt = cur.Features;

            if (TryBool(root, "sharing", out var v)) cur = cur with { Sharing = v };
            if (TryBool(root, "showCargo", out v)) cur = cur with { ShowCargo = v };
            if (TryBool(root, "showRoute", out v)) cur = cur with { ShowRoute = v };
            if (TryBool(root, "showCity", out v)) cur = cur with { ShowCity = v };
            if (TryBool(root, "showCountry", out v)) cur = cur with { ShowCountry = v };
            if (TryBool(root, "showDistance", out v)) cur = cur with { ShowDistance = v };
            if (TryBool(root, "routeFirst", out v)) cur = cur with { RouteFirst = v };
            if (TryBool(root, "compact", out v)) cur = cur with { Compact = v };
            if (TryBool(root, "activityImage", out v)) cur = cur with { ActivityImage = v };
            if (TryBool(root, "activityTimer", out v)) cur = cur with { ActivityTimer = v };
            if (TryBool(root, "previewUpdates", out v)) cur = cur with { PreviewUpdates = v };
            if (TryBool(root, "readerDisabled", out v)) cur = cur with { ReaderDisabled = v };
            if (TryInt(root, "retentionDays", out var rDays)) cur = cur with { RetentionDays = Math.Clamp(rDays, 0, 3650) };
            if (TryInt(root, "fuelThreshold", out var fuelT)) cur = cur with { FuelThreshold = Math.Clamp(fuelT, 0, 50) };
            if (TryInt(root, "privacyShortcut", out var pShort)) cur = cur with { PrivacyShortcut = Math.Clamp(pShort, 0, 3) };

            if (TryString(root, "language", out var lang) && lang is "en" or "es")
                cur = cur with { Language = lang };
            if (TryString(root, "discordLanguage", out var dLang) && dLang is "en" or "es")
                cur = cur with { DiscordLanguage = dLang };

            if (root.TryGetProperty("presenceOrder", out var pOrder) && pOrder.ValueKind == JsonValueKind.Array)
            {
                var order = pOrder.EnumerateArray().Select(e => e.GetString()).OfType<string>()
                    .Where(PresenceFormatter.Fields.Contains).Concat(PresenceFormatter.Fields).Distinct().ToArray();
                cur = cur with { PresenceOrder = order };
            }

            if (TryString(root, "discordMode", out var dMode) && dMode is "normal" or "stream" or "private")
                opt = opt with { DiscordMode = dMode };
            if (selectedTheme is not null)
                opt = opt with { DlcTheme = selectedTheme };
            if (TryString(root, "accentPreset", out var accent) && accent.Length is > 0 and <= 24)
                opt = opt with { AccentPreset = accent };

            if (TryBool(root, "miles", out v)) opt = opt with { Miles = v };
            if (TryBool(root, "clock12", out v)) opt = opt with { Clock12 = v };
            if (TryBool(root, "closeToTray", out v)) opt = opt with { CloseToTray = v };
            if (TryBool(root, "lowPower", out v)) opt = opt with { LowPower = v };
            if (TryBool(root, "sessionTimer", out v)) opt = opt with { SessionTimer = v };
            if (TryBool(root, "autoRecord", out v)) opt = opt with { AutoRecord = v };
            if (TryInt(root, "recordingLimitMb", out var recLim)) opt = opt with { RecordingLimitMb = Math.Clamp(recLim, 0, 50_000) };
            if (TryBool(root, "hideRoamingLocation", out v)) opt = opt with { HideRoamingLocation = v };
            if (TryBool(root, "hideDeliveryLocation", out v)) opt = opt with { HideDeliveryLocation = v };
            if (TryBool(root, "pauseShortcut", out v)) opt = opt with { PauseShortcut = v };
            if (TryBool(root, "journalFreeDrive", out v)) opt = opt with { JournalFreeDrive = v };
            if (TryBool(root, "recognizeMap", out v)) opt = opt with { RecognizeMap = v, RecognizeGameScreens = v || (opt.RecognizePhoto ?? opt.RecognizeGameScreens) };
            if (TryBool(root, "recognizePhoto", out v)) opt = opt with { RecognizePhoto = v, RecognizeGameScreens = v || (opt.RecognizeMap ?? opt.RecognizeGameScreens) };
            if (TryString(root, "alertMode", out var aMode) && aMode is "normal" or "job" or "always") opt = opt with { AlertMode = aMode };
            if (TryBool(root, "restNotice", out v)) opt = opt with { RestNotice = v };
            if (TryBool(root, "reconnectNotice", out v)) opt = opt with { ReconnectNotice = v };
            if (TryBool(root, "reduceMotion", out v)) opt = opt with { ReduceMotion = v };
            if (TryBool(root, "highContrast", out v)) opt = opt with { HighContrast = v };
            if (TryInt(root, "monthlyGoal", out var mGoal)) opt = opt with { MonthlyGoal = Math.Clamp(mGoal, 0, 100_000) };
            if (TryBool(root, "goalDeliveries", out v)) opt = opt with { GoalDeliveries = v };
            if (TryBool(root, "useCustomTemplates", out v)) opt = opt with { UseCustomTemplates = v };
            if (TryInt(root, "backupIntervalDays", out var bInt)) opt = opt with { BackupIntervalDays = Math.Clamp(bInt, 1, 30) };
            if (TryInt(root, "backupKeep", out var bKeep)) opt = opt with { BackupKeep = Math.Clamp(bKeep, 5, 20) };
            if (TryString(root, "backupFolder", out var bFold)) opt = opt with { BackupFolder = string.IsNullOrWhiteSpace(bFold) ? null : bFold };

            if (root.TryGetProperty("phaseTemplates", out var ptEl) && ptEl.ValueKind == JsonValueKind.Array)
            {
                var list = new List<PhaseTemplate>();
                foreach (var item in ptEl.EnumerateArray())
                {
                    var f = TryString(item, "first", out var fs) ? fs : "";
                    var s = TryString(item, "second", out var ss) ? ss : "";
                    list.Add(new PhaseTemplate(f, s));
                }
                if (list.Count == 4) opt = opt with { PhaseTemplates = list.ToArray() };
            }

            if (root.TryGetProperty("obs", out var obsEl) && obsEl.ValueKind == JsonValueKind.Object)
            {
                if (TryBool(obsEl, "browser", out v)) opt = opt with { ObsBrowser = v };
                if (TryBool(obsEl, "route", out v)) opt = opt with { ObsRoute = v };
                if (TryBool(obsEl, "distance", out v)) opt = opt with { ObsDistance = v };
                if (TryString(obsEl, "waiting", out var ow)) opt = opt with { ObsWaiting = string.IsNullOrWhiteSpace(ow) ? null : ow[..Math.Min(ow.Length, 120)] };
                if (TryString(obsEl, "position", out var op) && op is "left" or "center" or "right") opt = opt with { ObsPosition = op };
                if (TryInt(obsEl, "size", out var os)) opt = opt with { ObsSize = Math.Clamp(os, 75, 150) };
                if (TryInt(obsEl, "font", out var of)) opt = opt with { ObsFont = Math.Clamp(of, 14, 42) };
                if (TryInt(obsEl, "opacity", out var oo)) opt = opt with { ObsOpacity = Math.Clamp(oo, 0, 100) };
                if (TryInt(obsEl, "radius", out var or)) opt = opt with { ObsRadius = Math.Clamp(or, 0, 24) };
            }

            if (TryBool(root, "startsWithWindows", out var startWin))
            {
                try
                {
                    DesktopServices.SetStartup(startWin);
                    startsWithWindowsCached = startWin;
                }
                catch { }
            }

            SavePreferences(cur with { Options = opt });
            if (selectedTheme is not null)
            {
                themeSaveError = settingsError;
                BroadcastState();
            }
        }).ConfigureAwait(false);

        if (themeSaveError is not null) return UiServer.Json(500, new { error = themeSaveError });
        return UiServer.Json(200, new { ok = true });
    }

    private async Task<UiServer.HttpResponseData> HandleActionAsync(string body)
    {
        using var doc = ParseJsonBody(body);
        if (doc is null || !TryString(doc.RootElement, "action", out var action))
            return UiServer.Json(400, new { error = "Missing action" });
        var root = doc.RootElement;

        switch (action)
        {
            case "checkUpdates":
                await RefreshUpdateAsync().ConfigureAwait(false);
                await RunOnUiAsync(BroadcastState).ConfigureAwait(false);
                return UiServer.Json(200, new { ok = true, available = availableUpdate is not null, version = availableUpdate?.Version.ToString(3) });

            case "installUpdate":
            {
                var (target, alreadyDownloading) = await RunOnUiAsync<(AppUpdate? Target, bool InProgress)>(() =>
                {
                    if (updateDownloading) return (null, true);
                    if (availableUpdate is not { } update) return (null, false);
                    updateDownloading = true;
                    updateProgressPercent = 0;
                    return (update, false);
                }).ConfigureAwait(false);
                if (alreadyDownloading) return UiServer.Json(409, new { error = "An update is already in progress" });
                if (target is null) return UiServer.Json(400, new { error = "No update available" });
                var cancellation = lifetime.Token;
                try
                {
                    var exePath = Application.ExecutablePath;
                    await AppUpdater.DownloadAsync(target, exePath, cancellation, new Progress<(long Received, long? Total)>(p =>
                    {
                        Volatile.Write(ref updateProgressPercent,
                            p.Total is > 0 ? Math.Clamp((int)(p.Received * 100 / p.Total.Value), 0, 100) : 0);
                    })).ConfigureAwait(false);
                    await RunOnUiAsync(() =>
                    {
                        AppUpdater.Start(exePath, rollback: false, target.Sha256);
                        allowRealExit = true;
                        Close();
                    }).ConfigureAwait(false);
                    return UiServer.Json(200, new { ok = true });
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellation.IsCancellationRequested)
                {
                    await RunOnUiAsync(() =>
                    {
                        updateDownloading = false;
                        ShowStatusToast(L("No se pudo descargar la actualización.", "Could not download the update.") + $" ({ex.Message})");
                    }).ConfigureAwait(false);
                    return UiServer.Json(500, new { error = ex.Message });
                }
            }

            case "checkReaderVersion":
                try
                {
                    var ver = await DesktopServices.CheckReaderVersionAsync(lifetime.Token).ConfigureAwait(false);
                    cachedLatestReaderVersion = ver.ToString();
                    await RunOnUiAsync(() => { RefreshPresence(); }).ConfigureAwait(false);
                    return UiServer.Json(200, new { ok = true, latest = cachedLatestReaderVersion, bundled = PluginInstaller.BundledVersion });
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or FormatException)
                {
                    return UiServer.Json(502, new { error = L("No se pudo consultar la versión del lector.", "Could not check reader version.") });
                }
        }

        object? result = await RunOnUiAsync<object?>(() =>
        {
            switch (action)
            {
                case "toggleSharing": ToggleSharing(); break;
                case "pause15": PauseForMinutes(15); break;
                case "pause60": PauseForMinutes(60); break;
                case "resume": ResumeSharing(); break;
                case "togglePrivateDestination": ToggleDestinationPrivacy(); break;
                case "toggleDiscreet": ToggleDiscreetMode(); break;
                case "switchDiscordProfile":
                    if (TryString(root, "mode", out var mode) && mode is "normal" or "stream" or "private")
                        SwitchDiscordProfile(mode);
                    break;
                case "toggleDemo":
                    ToggleDemoMode(TryString(root, "scenario", out var sc) ? sc : demoScenario);
                    break;
                case "setDemoScenario":
                    if (TryString(root, "scenario", out var sc2) && sc2 is "roam" or "job" or "coach" or "paused")
                    {
                        demoScenario = sc2;
                        demoUntil = DateTimeOffset.UtcNow.AddMinutes(1);
                        publishImmediately = true;
                        RefreshPresence();
                    }
                    break;
                case "setGameScreen":
                    if (!TryString(root, "screen", out var scr) || string.IsNullOrEmpty(scr)) SetGameScreen(null);
                    else if (Enum.TryParse<GameScreen>(scr, true, out var gs)) SetGameScreen(gs);
                    break;
                case "retryGameSetup":
                    nextGameCheck = 0;
                    DiscoverGame();
                    RefreshPresence();
                    break;
                case "locateGame":
                {
                    using var picker = new FolderBrowserDialog { Description = L("Selecciona la carpeta de instalación de ETS2", "Select your ETS2 installation folder") };
                    if (picker.ShowDialog(this) == DialogResult.OK)
                    {
                        if (!SteamLocator.IsValidGamePath(picker.SelectedPath))
                            return new { ok = false, error = L("No se encontró bin/win_x64/eurotrucks2.exe en esa carpeta.", "Could not find bin/win_x64/eurotrucks2.exe in that folder.") };
                        SavePreferences(preferences with { GamePath = picker.SelectedPath });
                        PrepareGame(picker.SelectedPath);
                        RefreshPresence();
                    }
                    break;
                }
                case "toggleRecording":
                    if (recording is null)
                    {
                        if (StartRecording(false, Environment.TickCount64, JobId(liveSnapshot)))
                            ShowStatusToast(L("Grabación iniciada", "Recording started"));
                    }
                    else
                    {
                        var finished = FinishRecording();
                        if (finished == RecordingFinish.Saved) ShowStatusToast(L("Grabación guardada", "Recording saved"));
                        else if (finished == RecordingFinish.Empty) ShowStatusToast(L("Grabación vacía descartada", "Empty recording discarded"));
                    }
                    RefreshPresence();
                    break;
                case "pauseRecording":
                    PauseRecording();
                    RefreshPresence();
                    break;
                case "addMarker":
                    if (TryString(root, "label", out var label) && !string.IsNullOrWhiteSpace(label))
                    {
                        if (recording is not null && liveSnapshot is not null)
                        {
                            AppendFrame(liveSnapshot, Environment.TickCount64, label.Trim()[..Math.Min(label.Trim().Length, 50)]);
                            ShowStatusToast(L("Marcador añadido", "Marker added"));
                        }
                    }
                    else AddRecordingMarker();
                    RefreshPresence();
                    break;
                case "setReplayOpen":
                    if (TryBool(root, "open", out var rOpen))
                    {
                        replayOpen = rOpen;
                        publishImmediately = true;
                        RefreshPresence();
                    }
                    break;
                case "resetTemplates":
                    SavePreferences(preferences with { Options = preferences.Features with { PhaseTemplates = null, UseCustomTemplates = false } });
                    ShowStatusToast(L("Plantillas restablecidas", "Templates reset"));
                    break;
                case "rotateObsKey":
                    overlay?.Rotate(Guid.NewGuid().ToString("N")[..12]);
                    RefreshPresence();
                    ShowStatusToast(L("URL de OBS rotada", "OBS overlay URL rotated"));
                    break;
                case "openDataFolder":
                    OpenExternal(LocalData.Folder);
                    break;
                case "openRecordingsFolder":
                    Directory.CreateDirectory(LocalData.Recordings);
                    OpenExternal(LocalData.Recordings);
                    break;
                case "openPluginFolder":
                    if (SteamLocator.IsValidGamePath(gamePath))
                    {
                        var pDir = Path.Combine(gamePath!, "bin", "win_x64", "plugins");
                        if (Directory.Exists(pDir)) OpenExternal(pDir);
                    }
                    break;
                case "openExternal":
                    if (TryString(root, "url", out var extUrl) && Uri.TryCreate(extUrl, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http")
                        OpenExternal(uri.ToString());
                    break;
                case "pickBackupFolder":
                {
                    using var folder = new FolderBrowserDialog { Description = L("Carpeta para copias automáticas", "Folder for automatic backups") };
                    if (folder.ShowDialog(this) == DialogResult.OK)
                    {
                        SavePreferences(preferences with { Options = preferences.Features with { BackupFolder = folder.SelectedPath } });
                        ShowStatusToast(L("Carpeta de copias actualizada", "Backup folder updated"));
                    }
                    break;
                }
                case "backupNow":
                {
                    journal.Flush();
                    if (journal.Error == "journal.write")
                        return new { ok = false, error = L("No se pudo guardar el diario antes de crear la copia.", "Could not save the journal before backing up.") };
                    var includeRec = TryBool(root, "includeRecordings", out var ir) && ir;
                    using var picker = new SaveFileDialog
                    {
                        Filter = L("Copia de ETS2 (*.ets2backup)|*.ets2backup", "ETS2 backup (*.ets2backup)|*.ets2backup"),
                        FileName = $"ETS2-{DateTime.Today:yyyy-MM-dd}.ets2backup"
                    };
                    if (picker.ShowDialog(this) == DialogResult.OK)
                    {
                        SaveBackup(picker.FileName, includeRec);
                        RefreshPresence();
                        ShowStatusToast(L("Copia guardada", "Backup saved"));
                    }
                    break;
                }
                case "restoreBackup":
                {
                    if (liveSnapshot?.OnJob == true || recording is not null)
                        return new { ok = false, error = L("Termina la entrega y detén la grabación antes de restaurar.", "Finish the job and stop recording before restoring.") };
                    using var picker = new OpenFileDialog { Filter = L("Copia de ETS2 (*.ets2backup)|*.ets2backup", "ETS2 backup (*.ets2backup)|*.ets2backup") };
                    if (picker.ShowDialog(this) == DialogResult.OK)
                    {
                        var info = LocalData.InspectBackup(picker.FileName);
                        journal.Flush();
                        var snapshot = Path.Combine(LocalData.Folder, "backups", $"Antes-de-restaurar-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.ets2backup");
                        LocalData.Restore(picker.FileName, snapshot: snapshot);
                        preferences = AppSettings.Load();
                        journal = new TripJournal(LocalData.JournalPath(preferences.DriverProfile), backgroundSaves: true);
                        completedTrip = null;
                        privateDestination = true;
                        publishImmediately = true;
                        LoadCatalog();
                        gamePrepared = false;
                        setupError = null;
                        nextGameCheck = 0;
                        RegisterPrivacyShortcut();
                        RefreshPresence();
                        ShowStatusToast(L("Copia restaurada", "Backup restored"));
                        return new { ok = true, restored = true, counts = info.Counts, rollback = Path.GetFileName(snapshot) };
                    }
                    break;
                }
                case "togglePortable":
                {
                    var copyData = !root.TryGetProperty("copyData", out var cd) || cd.ValueKind != JsonValueKind.False;
                    journal.Flush();
                    var nextPortable = !LocalData.IsPortable;
                    LocalData.SetPortable(nextPortable, copyData);
                    ShowStatusToast(nextPortable
                        ? L("Modo portátil activado · Reinicia para aplicarlo", "Portable mode enabled · Restart to apply")
                        : L("Modo AppData activado · Reinicia para aplicarlo", "AppData mode enabled · Restart to apply"));
                    return new { ok = true, restartRequired = true, targetPortable = nextPortable };
                }
                case "restartApp":
                    allowRealExit = true;
                    Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true });
                    Close();
                    break;
                case "pruneStorage":
                    LocalData.PruneRecordings(preferences.RetentionDays > 0 ? preferences.RetentionDays : 30, recordingPath, preferences.Features.Automation);
                    RefreshPresence();
                    ShowStatusToast(L("Almacenamiento optimizado", "Storage cleaned"));
                    break;
                case "importCatalog":
                {
                    using var picker = new OpenFileDialog { Filter = "JSON (*.json)|*.json" };
                    if (picker.ShowDialog(this) == DialogResult.OK)
                    {
                        var bytes = File.ReadAllBytes(picker.FileName);
                        if (bytes.Length > 5_000_000) return new { ok = false, error = L("Archivo demasiado grande (máx 5 MB).", "File too large (max 5 MB).") };
                        using (var ms = new MemoryStream(bytes)) _ = new CityLookup(ms);
                        var catalogsDir = Path.Combine(LocalData.Folder, "catalogs");
                        Directory.CreateDirectory(catalogsDir);
                        var safeName = Path.GetFileName(picker.FileName);
                        File.WriteAllBytes(Path.Combine(catalogsDir, safeName), bytes);
                        SavePreferences(preferences with { CityCatalog = safeName });
                        LoadCatalog();
                        RefreshPresence();
                        ShowStatusToast(L($"Catálogo {safeName} cargado", $"Loaded catalog {safeName}"));
                    }
                    break;
                }
                case "resetCatalog":
                    SavePreferences(preferences with { CityCatalog = null });
                    LoadCatalog();
                    RefreshPresence();
                    ShowStatusToast(L("Catálogo por defecto restaurado", "Built-in catalog restored"));
                    break;
                case "switchDriver":
                {
                    var dName = TryString(root, "name", out var dn) ? dn.Trim() : "";
                    if (dName.Length > 48) dName = dName[..48];
                    var existing = (preferences.Drivers ?? []).ToList();
                    if (!string.IsNullOrEmpty(dName) && !existing.Contains(dName, StringComparer.OrdinalIgnoreCase))
                        existing.Add(dName);
                    if (!SavePreferences(preferences with { DriverProfile = dName, Drivers = existing.ToArray() }))
                        return new { ok = false, error = settingsError };
                    RefreshPresence();
                    ShowStatusToast(string.IsNullOrEmpty(dName) ? L("Perfil principal activo", "Primary driver active") : L($"Perfil {dName} activo", $"Switched to driver {dName}"));
                    break;
                }
                case "removeDriver":
                {
                    if (!TryString(root, "name", out var delName) || string.IsNullOrWhiteSpace(delName)) break;
                    var list = (preferences.Drivers ?? []).Where(d => !string.Equals(d, delName.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
                    var activeDriver = string.Equals(preferences.DriverProfile, delName.Trim(), StringComparison.OrdinalIgnoreCase) ? "" : preferences.DriverProfile;
                    if (!SavePreferences(preferences with { DriverProfile = activeDriver, Drivers = list }))
                        return new { ok = false, error = settingsError };
                    RefreshPresence();
                    break;
                }
                case "hideToTray":
                    HideToTray();
                    break;
                case "quit":
                    allowRealExit = true;
                    Close();
                    break;
                default:
                    return new { ok = false, error = "Unknown action" };
            }
            return new { ok = true };
        }).ConfigureAwait(false);

        return UiServer.Json(200, result ?? new { ok = true });
    }

    private async Task<UiServer.HttpResponseData> HandlePreviewAsync(string body)
    {
        using var doc = ParseJsonBody(body);
        if (doc is null) return UiServer.Json(400, new { error = "Invalid JSON" });
        var root = doc.RootElement;

        var stage = TryInt(root, "stage", out var st) ? Math.Clamp(st, 0, 3) : 1;
        var p1 = TryString(root, "first", out var f1) ? f1 : "";
        var p2 = TryString(root, "second", out var f2) ? f2 : "";
        var useCustom = TryBool(root, "useCustom", out var uc) && uc;

        var evaluated = await RunOnUiAsync(() =>
        {
            var previewSettings = preferences;
            if (TryString(root, "discordLanguage", out var dl) && dl is "en" or "es")
                previewSettings = previewSettings with { DiscordLanguage = dl };
            if (TryString(root, "discordMode", out var dm) && dm is "normal" or "stream" or "private")
                previewSettings = previewSettings with { Options = previewSettings.Features with { DiscordMode = dm } };
            if (TryBool(root, "miles", out var m))
                previewSettings = previewSettings with { Options = previewSettings.Features with { Miles = m } };
            if (TryBool(root, "showCargo", out var sc)) previewSettings = previewSettings with { ShowCargo = sc };
            if (TryBool(root, "showRoute", out var sr)) previewSettings = previewSettings with { ShowRoute = sr };
            if (TryBool(root, "showCity", out var sci)) previewSettings = previewSettings with { ShowCity = sci };
            if (TryBool(root, "showCountry", out var sco)) previewSettings = previewSettings with { ShowCountry = sco };
            if (TryBool(root, "showDistance", out var sd)) previewSettings = previewSettings with { ShowDistance = sd };

            var (sample, sampleCity, sampleCountry) = stage switch
            {
                PresenceFormatter.StageRoam => (SampleRoam, "Madrid", "ES"),
                PresenceFormatter.StageCoach => (SampleCoach, "Chambéry", "FR"),
                PresenceFormatter.StagePaused => (SampleFreight with { Paused = true }, "Drammen", "NO"),
                _ => (SampleFreight, "Drammen", "NO")
            };

            if (liveSnapshot is not null && PresenceFormatter.StageFor(liveSnapshot) == stage)
            {
                sample = liveSnapshot;
                sampleCity = city ?? sampleCity;
                sampleCountry = currentCountry ?? sampleCountry;
            }

            if (useCustom)
            {
                var (card, raw1, raw2) = PresenceFormatter.FormatWithTemplate(sample, sampleCity, previewSettings, sampleCountry, new PhaseTemplate(p1, p2));
                var unknown = PresenceFormatter.UnknownTokens(p1).Concat(PresenceFormatter.UnknownTokens(p2)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                return new
                {
                    details = card.Details,
                    state = card.State,
                    rawFirst = raw1,
                    rawSecond = raw2,
                    unknownTokens = unknown,
                    imageUrl = DiscordArtUrl(DiscordIdentity.ImageFor(previewSettings.SharesCountry ? sampleCountry : null, true, previewSettings.DiscordLanguage == "en", sample.Coach),
                        sample.Coach, previewSettings.DiscordLanguage == "en", sampleCountry)
                };
            }
            var std = PresenceFormatter.Format(sample, previewSettings.Features.DiscordMode == "stream" ? null : sampleCity,
                previewSettings with { Options = previewSettings.Features with { UseCustomTemplates = false } }, sampleCountry);
            return new
            {
                details = std.Details,
                state = std.State,
                rawFirst = std.Details,
                rawSecond = std.State,
                unknownTokens = Array.Empty<string>(),
                imageUrl = DiscordArtUrl(DiscordIdentity.ImageFor(previewSettings.SharesCountry ? sampleCountry : null, true, previewSettings.DiscordLanguage == "en", sample.Coach),
                    sample.Coach, previewSettings.DiscordLanguage == "en", sampleCountry)
            };
        }).ConfigureAwait(false);

        return UiServer.Json(200, evaluated);
    }

    private TelemetryReplay.RecordingMetadata? ReadRecordingMetadata(FileInfo info)
    {
        var path = info.FullName;
        var length = info.Length;
        var modified = info.LastWriteTimeUtc;
        lock (recordingMetadataLock)
        {
            if (recordingMetadata.TryGetValue(path, out var entry) && entry.Bytes == length && entry.Modified == modified)
                return entry.Value;
        }

        TelemetryReplay.RecordingMetadata? metadata;
        try { metadata = TelemetryReplay.ReadHeader(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException) { return null; }
        lock (recordingMetadataLock)
        {
            if (recordingMetadata.Count >= 128 && !recordingMetadata.ContainsKey(path))
                recordingMetadata.Remove(recordingMetadata.Keys.First());
            recordingMetadata[path] = (length, modified, metadata);
        }
        return metadata;
    }

    private async Task<UiServer.HttpResponseData> HandleReplaysGetListAsync()
    {
        var activeRecPath = await RunOnUiAsync(() => recordingPath).ConfigureAwait(false);
        var list = await Task.Run(() =>
        {
            var favorites = LocalData.RecordingFavorites();
            var active = new List<object>();
            long activeBytes = 0;
            foreach (var f in LocalData.RecordingFiles())
            {
                var info = new FileInfo(f);
                activeBytes += info.Length;
                var meta = ReadRecordingMetadata(info);
                active.Add(new
                {
                    file = Path.GetFileName(f),
                    trashed = false,
                    active = string.Equals(f, activeRecPath, StringComparison.OrdinalIgnoreCase),
                    bytes = info.Length,
                    modified = info.LastWriteTimeUtc,
                    favorite = favorites.Contains(LocalData.RecordingKey(f)),
                    origin = meta?.Origin ?? "",
                    destination = meta?.Destination ?? "",
                    truck = meta?.Truck ?? "",
                    durationMs = meta?.Duration ?? 0,
                    frameCount = meta?.FrameCount ?? 0,
                    markersCount = meta?.MarkersCount ?? 0,
                    journeyType = meta?.JourneyType ?? "delivery",
                    created = meta?.Created ?? info.LastWriteTimeUtc
                });
            }
            var trashed = LocalData.TrashedRecordings().Select(f =>
            {
                var info = new FileInfo(f);
                var meta = ReadRecordingMetadata(info);
                return (object)new
                {
                    file = Path.GetFileName(f),
                    trashed = true,
                    active = false,
                    bytes = info.Length,
                    modified = info.LastWriteTimeUtc,
                    favorite = favorites.Contains(LocalData.RecordingKey(f)),
                    origin = meta?.Origin ?? "",
                    destination = meta?.Destination ?? "",
                    truck = meta?.Truck ?? "",
                    durationMs = meta?.Duration ?? 0,
                    frameCount = meta?.FrameCount ?? 0,
                    markersCount = meta?.MarkersCount ?? 0,
                    journeyType = meta?.JourneyType ?? "delivery",
                    created = meta?.Created ?? info.LastWriteTimeUtc
                };
            }).ToArray();
            return new { active = active.ToArray(), trashed, totalBytes = activeBytes };
        }).ConfigureAwait(false);

        return UiServer.Json(200, list);
    }

    private async Task<UiServer.HttpResponseData> HandleReplayLoadAsync(Dictionary<string, string> query)
    {
        if (!query.TryGetValue("file", out var name) || string.IsNullOrWhiteSpace(name) || Path.GetFileName(name) != name)
            return UiServer.Json(400, new { error = "Invalid recording name" });

        var trashed = query.TryGetValue("trash", out var tr) && tr == "1";
        var path = trashed
            ? LocalData.TrashedRecordings().FirstOrDefault(f => string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase))
            : LocalData.FindRecording(name);
        if (path is null || !File.Exists(path))
            return UiServer.Json(404, new { error = "Recording not found" });

        await apiReplayGate.WaitAsync(lifetime.Token).ConfigureAwait(false);
        try
        {
            var data = await Task.Run(() =>
            {
                var detailed = TelemetryReplay.ReadDetailed(path, lifetime.Token);
                var frames = detailed.Frames;
                var milestones = TelemetryReplay.Milestones(frames).Select(m => new { elapsedMs = m.Elapsed, kind = m.Kind }).ToArray();
                var durationMs = frames.Count > 0 ? frames[^1].ElapsedMs : 0;

                // Downsample smoothly for timeline & route polyline while keeping all milestones intact
                var step = Math.Max(1, frames.Count / 1600);
                var points = new List<object>();
                for (var i = 0; i < frames.Count; i++)
                {
                    var fr = frames[i];
                    var isEdge = i == 0 || i == frames.Count - 1 || !string.IsNullOrEmpty(fr.Marker) || !string.IsNullOrEmpty(fr.Event);
                    if (!isEdge && i % step != 0) continue;
                    var t = fr.Trip;
                    points.Add(new
                    {
                        elapsedMs = fr.ElapsedMs,
                        marker = fr.Marker,
                        ev = fr.Event,
                        note = fr.Note,
                        onJob = t?.OnJob ?? false,
                        paused = t?.Paused ?? false,
                        coach = t?.Coach ?? false,
                        cargo = t?.Cargo ?? "",
                        origin = t?.SourceCity ?? "",
                        destination = t?.DestinationCity ?? "",
                        x = t is not null ? Math.Round(t.X, 0) : (double?)null,
                        z = t is not null ? Math.Round(t.Z, 0) : (double?)null,
                        remainingKm = t?.RemainingKm is { } km ? Math.Round(km, 1) : (double?)null,
                        speedKph = t?.Signals is { Speed: var sp } && float.IsFinite(sp) ? Math.Round(Math.Abs(sp) * 3.6, 0) : (double?)null,
                        truck = t?.Truck is { } tk ? $"{tk.Brand} {tk.Model}".Trim() : "",
                        fuelPercent = t?.Truck?.FuelPercent is { } fp ? Math.Round(fp, 0) : (double?)null
                    });
                }

                return new
                {
                    file = Path.GetFileName(path),
                    recoveredTail = detailed.RecoveredTail,
                    durationMs,
                    totalFrames = frames.Count,
                    metadata = detailed.Metadata,
                    milestones,
                    frames = points
                };
            }).ConfigureAwait(false);

            return UiServer.Json(200, data);
        }
        finally
        {
            apiReplayGate.Release();
        }
    }

    private async Task<UiServer.HttpResponseData> HandleReplaysPostAsync(string body)
    {
        using var doc = ParseJsonBody(body);
        if (doc is null || !TryString(doc.RootElement, "op", out var op) || !TryString(doc.RootElement, "file", out var name) || Path.GetFileName(name) != name)
            return UiServer.Json(400, new { error = "Invalid request" });
        var root = doc.RootElement;

        var activeRecPath = await RunOnUiAsync(() => recordingPath).ConfigureAwait(false);
        var path = op == "restore"
            ? LocalData.TrashedRecordings().FirstOrDefault(f => string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase))
            : LocalData.FindRecording(name);

        if (path is null || !File.Exists(path)) return UiServer.Json(404, new { error = "Not found" });
        if (string.Equals(path, activeRecPath, StringComparison.OrdinalIgnoreCase))
            return UiServer.Json(409, new { error = L("Detén la grabación activa antes de modificar este archivo.", "Stop active recording before modifying this file.") });

        switch (op)
        {
            case "favorite":
                LocalData.SetRecordingFavorite(path, TryBool(root, "favorite", out var fav) && fav);
                return UiServer.Json(200, new { ok = true });
            case "trash":
                LocalData.TrashRecording(path);
                return UiServer.Json(200, new { ok = true });
            case "restore":
                LocalData.RestoreRecording(path);
                return UiServer.Json(200, new { ok = true });
            case "trim":
                if (!root.TryGetProperty("startMs", out var sEl) || !root.TryGetProperty("endMs", out var eEl)
                    || !sEl.TryGetInt64(out var startMs) || !eEl.TryGetInt64(out var endMs))
                    return UiServer.Json(400, new { error = "Invalid bounds" });
                var detailed = TelemetryReplay.ReadDetailed(path);
                var trimmed = TelemetryReplay.Trim(detailed.Frames, startMs, endMs);
                var dir = Path.GetDirectoryName(path)!;
                var stem = Path.GetFileNameWithoutExtension(path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? path[..^3] : path);
                var outPath = Path.Combine(dir, $"{stem}-trim-{Guid.NewGuid().ToString("N")[..4]}.jsonl.gz");
                TelemetryReplay.Save(outPath, trimmed, detailed.Metadata?.StartedAt);
                return UiServer.Json(200, new { ok = true, created = Path.GetFileName(outPath) });
            default:
                return UiServer.Json(400, new { error = "Unknown op" });
        }
    }

    private async Task<UiServer.HttpResponseData> HandleDiagnosticsAsync()
    {
        var snap = await RunOnUiAsync(() =>
        {
            var gameExeVersion = SteamLocator.IsValidGamePath(gamePath)
                ? FileVersionInfo.GetVersionInfo(Path.Combine(gamePath!, "bin", "win_x64", "eurotrucks2.exe")).FileVersion : null;
            var pluginsDir = SteamLocator.IsValidGamePath(gamePath) ? Path.Combine(gamePath!, "bin", "win_x64", "plugins") : null;
            var rencloudInstalled = pluginsDir is not null && File.Exists(Path.Combine(pluginsDir, "scs-telemetry.dll"));
            var coachInstalled = pluginsDir is not null && File.Exists(Path.Combine(pluginsDir, "coach-telemetry.dll"));
            var recordingsCount = LocalData.RecordingFiles().Count();
            var recordingsBytes = LocalData.RecordingBytes(recordingPath);

            string webViewVersion = "";
            try { webViewVersion = Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString(); }
            catch { }

            return new
            {
                appVersion = DesktopServices.Version.ToString(3),
                dataFolder = LocalData.Folder,
                portable = LocalData.IsPortable,
                gamePath = gamePath ?? "",
                gameVersion = gameExeVersion ?? "",
                gamePrepared,
                restartNeeded,
                rencloudInstalled,
                coachInstalled,
                lastRevision,
                expectedRevision = TelemetryReader.ExpectedRevision,
                bundledReaderVersion = PluginInstaller.BundledVersion,
                latestReaderVersion = cachedLatestReaderVersion,
                webView2Version = webViewVersion,
                ocrAvailable = GameScreenReader.HasRecognitionLanguage,
                screenDiagnostic = ScreenDiagnostic(),
                citiesLoaded = cities.Cities.Count,
                countriesLoaded = cities.RecognizedCountries,
                activeCatalog = activeCatalog ?? "built-in",
                journalTrips = journal.Entries.Count,
                journalTrash = journal.Trash.Count,
                recordingsCount,
                recordingsBytes,
                obsUrl = overlay?.Url ?? "",
                discordReady,
                discordConfirmed,
                discordError = lastDiscordError,
                readerError,
                setupError
            };
        }).ConfigureAwait(false);

        return UiServer.Json(200, snap);
    }

    private static JsonDocument? ParseJsonBody(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        try { return JsonDocument.Parse(body); }
        catch (JsonException) { return null; }
    }

    private static Dictionary<string, string> ParseQuery(string q)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in q.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = pair.IndexOf('=');
            var key = Uri.UnescapeDataString(idx >= 0 ? pair[..idx] : pair);
            var val = idx >= 0 ? Uri.UnescapeDataString(pair[(idx + 1)..]) : "";
            map[key] = val;
        }
        return map;
    }

    private static bool TryBool(JsonElement el, string prop, out bool val)
    {
        if (el.TryGetProperty(prop, out var p) && p.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            val = p.GetBoolean();
            return true;
        }
        val = false;
        return false;
    }

    private static bool TryInt(JsonElement el, string prop, out int val)
    {
        if (el.TryGetProperty(prop, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out val))
            return true;
        val = 0;
        return false;
    }

    private static bool TryString(JsonElement el, string prop, out string val)
    {
        if (el.TryGetProperty(prop, out var p) && p.ValueKind == JsonValueKind.String && p.GetString() is { } s)
        {
            val = s;
            return true;
        }
        val = "";
        return false;
    }
}
