using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using DiscordRPC;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Ets2DiscordPresence;

internal sealed partial class MainForm : Form
{
    private static readonly TelemetrySnapshot SampleFreight = new(
        false, true, "Excavator", "Oslo", "Bergen", 11_200, -42_800, 215_000, 12,
        1, 14 * 60 + 20, 9_400, 460,
        new TripSignals(1180, 0, false, false, true, false, false, false, 22.5f, 14_820, 310, 0, "demo-freight", "bergen", 18450),
        new TruckInfo("Volvo", "FH16 780", 485, 800, 1620));

    private static readonly TelemetrySnapshot SampleRoam = new(
        false, false, "", "", "", -65_398, 48_701, 0, 12,
        1, 16 * 60 + 10, 0, 0,
        new TripSignals(0, 0, false, false, false, false, false, false, 21.1f, 38_410, 420, 0, "demo-roam"),
        new TruckInfo("Scania", "S730 Highline", 610, 1000, 2180));

    private static readonly TelemetrySnapshot SampleCoach = new(
        false, true, "", "Lyon", "Paris", -21_500, 27_000, 192_000, 12,
        1, 11 * 60 + 45, 7_800, 465,
        new TripSignals(980, 0, false, false, true, false, false, false, 25.0f, 9_210, 265, 0, "demo-coach", "paris"),
        new TruckInfo("Volvo", "9700 DD", 390, 600, 1340),
        Coach: true);

    private readonly System.Windows.Forms.Timer timer = new() { Interval = 1500 };
    private readonly System.Windows.Forms.Timer presenceTimer = new() { Interval = 500 };
    private readonly DiscordRpcClient discord = new(DiscordIdentity.ApplicationId);
    private readonly CancellationTokenSource lifetime = new();
    private readonly HttpClient previewClient = new() { Timeout = TimeSpan.FromSeconds(5) };
    private readonly Icon appIcon;
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip trayMenu = new();
    private readonly ToolStripMenuItem trayHeader = new() { Enabled = false };
    private readonly ToolStripMenuItem trayDiscordHeader = new() { Enabled = false };
    private readonly ToolStripMenuItem trayOpen = new();
    private readonly ToolStripMenuItem trayPause15 = new();
    private readonly ToolStripMenuItem trayPause60 = new();
    private readonly ToolStripMenuItem trayResume = new();
    private readonly ToolStripMenuItem trayDiscreet = new();
    private readonly ToolStripMenuItem trayHideDest = new();
    private readonly ToolStripMenuItem trayDemo = new();
    private readonly ToolStripMenuItem trayDataDir = new();
    private readonly ToolStripMenuItem trayExit = new();
    private readonly ToolStripMenuItem trayScreenMenu = new();

    private readonly WebView2 webView = new() { Dock = DockStyle.Fill };
    private UiServer? uiServer;
    private bool webReady;
    private bool allowRealExit;

    private CityLookup cities;
    private string? activeCatalog;
    private TripJournal journal;
    private TripEntry? completedTrip;
    private AppSettings preferences = AppSettings.Load();
    private readonly PresencePublication publication = new();
    private PresenceText? pendingPresence;
    private volatile PresenceText? lastSent;
    private volatile bool discordReady;
    private volatile bool discordWasReady;
    private volatile bool discordConfirmed;
    private string? lastDiscordError;
    private long lastDiscordConnection;
    private long lastDiscordAcknowledgement;
    private int connectionGeneration;
    private bool publishImmediately;

    private TelemetrySnapshot? liveSnapshot;
    private bool gameRunning;
    private DateTime? sessionStarted;
    private readonly DrivingActivity drivingActivity = new();
    private DateTime? activityStarted;
    private string? activityKey;
    private string? readerError;
    private string? setupError;
    private string? settingsError;
    private string? quotaWarning;
    private string? gamePath;
    private bool gamePrepared;
    private bool canLocateGame;
    private bool restartNeeded;
    private long nextGameCheck;
    private ulong? lastFrame;
    private long lastFrameAt;
    private long lastGoodTelemetryAt;
    private long lastKnownCountryAt;
    private uint? lastRevision;
    private string? city;
    private string? cityCandidate;
    private int citySamples;
    private string? currentCountry;
    private string? countryCandidate;
    private int countrySamples;

    private double? lastRemaining;
    private float? lastEta;
    private string? lastRouteKey;
    private double? etaDeltaMinutes;
    private long routeChangedUntil;
    private bool routeRecalculated;
    private int stableRouteSamples;
    private bool lowFuel;
    private int previousFuelThreshold;
    private bool fuelAlerted;
    private string? fuelTruck;
    private bool connectedBefore;
    private bool restAlerted;

    private bool privateDestination;
    private DateTimeOffset? privateUntil;
    private bool privateForSession;
    private DateTimeOffset? pauseUntil;
    private bool pauseUntilNextJob;
    private string? pauseJob;
    private bool PublishingPaused(DateTimeOffset utc) => pauseUntilNextJob || pauseUntil > utc;
    private DateTimeOffset? demoUntil;
    private string demoScenario = "job";
    private bool replayOpen;
    private StreamWriter? recording;
    private long recordingStarted;
    private string? recordingPath;
    private BrowserOverlay? overlay;
    private AppUpdate? availableUpdate;
    private DateTimeOffset? updateCheckedAt;
    private bool updateCheckFailed;
    private bool updateDownloading;
    private int updateProgressPercent;
    private bool retentionChecked;
    private bool hotkeyRegistered;
    private bool pauseHotkeyRegistered;
    private const int PrivacyHotkeyId = 81;

    private readonly Dictionary<string, (ArtworkAvailability Status, long Until)> activityArtworkChecks = [];
    private readonly HashSet<string> artworkChecksPending = [];
    private readonly List<string> toastQueue = [];
    private string? latestStateJson;
    private readonly object stateLock = new();
    private string? lastTrayTip;
    private readonly bool startMinimized;
    private FormWindowState restoredWindowState = FormWindowState.Normal;

    private bool English => !string.Equals(preferences.Language, "es", StringComparison.OrdinalIgnoreCase);
    private string L(string es, string en) => English ? en : es;
    internal static DateTime StartOfWeek(DateTime date) => date.Date.AddDays(-((int)date.DayOfWeek + 6) % 7);

    public MainForm(bool startMinimized = false, Action? confirmStartup = null, bool localControl = true)
    {
        this.startMinimized = startMinimized;
        journal = new TripJournal(LocalData.JournalPath(preferences.DriverProfile), backgroundSaves: true);
        Text = "ETS2 Discord Presence";
        ClientSize = new Size(1180, 780);
        MinimumSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(11, 13, 18);
        ForeColor = Color.FromArgb(241, 243, 247);

        using var iconData = AppResources.Open("ets2-presence.ico");
        appIcon = new Icon(iconData);
        Icon = appIcon;

        using var cityData = AppResources.Open("cities_default.json");
        cities = new CityLookup(cityData);
        LoadCatalog();

        webView.DefaultBackgroundColor = Color.FromArgb(11, 13, 18);
        Controls.Add(webView);

        tray = new NotifyIcon { Icon = appIcon, Text = "ETS2 Discord Presence", Visible = true, ContextMenuStrip = trayMenu };
        BuildTrayMenu();
        tray.DoubleClick += (_, _) => RestoreWindow();

        if (startMinimized)
        {
            WindowState = FormWindowState.Minimized;
            ShowInTaskbar = false;
        }

        Resize += (_, _) =>
        {
            if (WindowState == FormWindowState.Minimized && Visible && preferences.Features.CloseToTray)
                HideToTray();
            else if (WindowState != FormWindowState.Minimized)
                restoredWindowState = WindowState;
        };

        timer.Tick += (_, _) => RefreshPresence();
        presenceTimer.Tick += (_, _) =>
        {
            presenceTimer.Stop();
            var presence = pendingPresence;
            pendingPresence = null;
            if (!discordReady) return;
            Publish(presence);
            BroadcastState();
        };

        RememberWindow(this, "main");
        Shown += async (_, _) => await InitializeAsync(confirmStartup, localControl);
        FormClosing += (_, args) =>
        {
            if (!allowRealExit && args.CloseReason == CloseReason.UserClosing && preferences.Features.CloseToTray)
            {
                args.Cancel = true;
                HideToTray();
            }
        };
        FormClosed += (_, _) => ShutdownResources();
    }

    private async Task InitializeAsync(Action? confirmStartup, bool localControl)
    {
        ApplyDarkTitlebar();
        try
        {
            uiServer = new UiServer(GetLatestStateJson, HandleApiRequestAsync);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not start local UI server: {ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            allowRealExit = true;
            Close();
            return;
        }

        StartBackendServices();
        if (localControl) StartLocalEngine();
        RefreshPresence();

        try
        {
            var env = await CoreWebView2Environment.CreateAsync(userDataFolder: Path.Combine(LocalData.Folder, "webview2"));
            if (IsDisposed) return;
            await webView.EnsureCoreWebView2Async(env);
            if (IsDisposed) return;

            var core = webView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.NavigationStarting += (_, args) =>
            {
                if (!args.Uri.StartsWith(uiServer.Url, StringComparison.OrdinalIgnoreCase))
                    args.Cancel = true;
            };
            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                if (Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http")
                    OpenExternal(uri.ToString());
            };
            core.ProcessFailed += (_, args) =>
            {
                if (args.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited && !IsDisposed)
                    BeginInvoke(() => webView.Reload());
            };

            if (confirmStartup is not null)
                core.NavigationCompleted += (_, result) => { if (result.IsSuccess) confirmStartup(); };
            webReady = true;
            webView.Source = new Uri(uiServer.Url);
            if (startMinimized) HideToTray();
        }
        catch (Exception)
        {
            var msg = L(
                "No se pudo inicializar Microsoft Edge WebView2 Runtime.\n\nInstálalo desde developer.microsoft.com/microsoft-edge/webview2/ y vuelve a abrir ETS2 Discord Presence.",
                "Could not initialize Microsoft Edge WebView2 Runtime.\n\nInstall it from developer.microsoft.com/microsoft-edge/webview2/ and reopen ETS2 Discord Presence.");
            MessageBox.Show(this, msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            OpenExternal("https://developer.microsoft.com/microsoft-edge/webview2/");
            allowRealExit = true;
            Close();
        }
    }

    private void StartBackendServices()
    {
        if (AppSettings.RecoveredSettings)
            settingsError = L("Se recuperó la última copia válida de los ajustes.", "Recovered the last valid copy of your settings.");
        AppUpdater.CleanWorker(Application.ExecutablePath);
        if (AppUpdater.ConsumeFailure(Application.ExecutablePath) is { } failure)
            settingsError = L("La actualización no se pudo completar.", "The update could not be completed.")
                + (failure.Length == 0 ? "" : $" {failure}");

        discord.OnReady += (_, _) =>
        {
            discordWasReady = true;
            Interlocked.Exchange(ref lastDiscordConnection, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            lastDiscordError = null;
            Interlocked.Increment(ref connectionGeneration);
            discordReady = true;
            if (!IsDisposed && IsHandleCreated) BeginInvoke(RefreshPresence);
        };
        discord.OnPresenceUpdate += (_, message) =>
        {
            var sent = lastSent;
            discordConfirmed = discordReady && sent is not null && message.Presence is { } ack
                && ack.Details == sent.Details && ack.State == sent.State;
            if (discordConfirmed) Interlocked.Exchange(ref lastDiscordAcknowledgement, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (!IsDisposed && IsHandleCreated) BeginInvoke(BroadcastState);
        };
        discord.OnClose += (_, _) =>
        {
            discordReady = false;
            discordConfirmed = false;
            if (!IsDisposed && IsHandleCreated) BeginInvoke(BroadcastState);
        };
        discord.OnConnectionFailed += (_, _) =>
        {
            discordReady = false;
            discordConfirmed = false;
            lastDiscordError = "connection_failed";
            if (!IsDisposed && IsHandleCreated) BeginInvoke(BroadcastState);
        };

        discord.Initialize();
        DiscoverGame();
        timer.Start();

        if (!retentionChecked)
        {
            retentionChecked = true;
            var retention = preferences.RetentionDays;
            var automation = preferences.Features.Automation;
            var active = recordingPath;
            _ = Task.Run(() =>
            {
                try { LocalData.PruneRecordings(retention, active, automation); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { }
            });
        }
        _ = RefreshUpdateAsync();
    }

    private readonly TelemetryReader telemetryReader = new();
    private int? gameProcessId;

    private void ShutdownResources()
    {
        lifetime.Cancel();
        timer.Dispose();
        telemetryReader.Dispose();
        presenceTimer.Dispose();
        photoWatcher?.Dispose();
        try { discord.ClearPresence(); } catch { }
        discord.Dispose();
        tray.Visible = false;
        tray.Dispose();
        trayMenu.Dispose();

        var closingDrive = journal.ObserveDrive(null, DateTimeOffset.UtcNow, Environment.TickCount64, false, false);
        if (closingDrive?.JourneyType == "coach" && recordedJob?.StartsWith("coach|", StringComparison.Ordinal) == true
            && recordingPath is { } closingPath && recordingFrames > 0)
            journal.AttachRecording(closingDrive.Id, Path.GetFileName(closingPath));
        FinishRecording();
        journal.Flush();
        overlay?.Dispose();
        uiServer?.Dispose();
        previewClient.Dispose();
        appIcon.Dispose();
        lifetime.Dispose();
    }

    private async void HideToTray()
    {
        ShowInTaskbar = false;
        Hide();
        webView.Visible = false;
        if (webReady && webView.CoreWebView2 is { } core)
        {
            try { await core.TrySuspendAsync(); }
            catch (Exception) { }
        }
    }

    internal void RestoreWindow()
    {
        if (IsDisposed) return;
        webView.Visible = true;
        ShowInTaskbar = true;
        Show();
        WindowState = restoredWindowState == FormWindowState.Minimized ? FormWindowState.Normal : restoredWindowState;
        Activate();
        BeginInvoke(() =>
        {
            if (IsDisposed) return;
            RefreshPresence();
            BroadcastState();
        });
    }

    private void BuildTrayMenu()
    {
        trayMenu.Items.AddRange([
            trayHeader,
            trayDiscordHeader,
            new ToolStripSeparator(),
            trayOpen,
            new ToolStripSeparator(),
            trayPause15,
            trayPause60,
            trayResume,
            new ToolStripSeparator(),
            trayDiscreet,
            trayHideDest,
            trayScreenMenu,
            trayDemo,
            trayDataDir,
            new ToolStripSeparator(),
            trayExit
        ]);

        trayOpen.Click += (_, _) => RestoreWindow();
        trayPause15.Click += (_, _) => { PauseForMinutes(15); };
        trayPause60.Click += (_, _) => { PauseForMinutes(60); };
        trayResume.Click += (_, _) => { ResumeSharing(); };
        trayDiscreet.Click += (_, _) => { ToggleDiscreetMode(); };
        trayHideDest.Click += (_, _) => { ToggleDestinationPrivacy(); };
        trayDemo.Click += (_, _) => { ToggleDemoMode("job"); };
        trayDataDir.Click += (_, _) => OpenExternal(LocalData.Folder);
        trayExit.Click += (_, _) => { allowRealExit = true; Close(); };

        AddGameScreenMenu(trayScreenMenu);
        trayMenu.Opening += (_, _) => UpdateTrayMenuLabels();
        UpdateTrayMenuLabels();
    }

    private void UpdateTrayMenuLabels()
    {
        var paused = !preferences.Sharing || PublishingPaused(DateTimeOffset.UtcNow) || privateForSession || privateUntil > DateTimeOffset.UtcNow;
        trayHeader.Text = "ETS2: " + CurrentGamePhaseLabel();
        trayDiscordHeader.Text = "Discord: " + CurrentDiscordStatusLabel();
        trayOpen.Text = L("Abrir ETS2 Discord Presence", "Open ETS2 Discord Presence");
        trayPause15.Text = L("Pausar 15 minutos", "Pause 15 minutes");
        trayPause60.Text = L("Pausar 1 hora", "Pause 1 hour");
        trayResume.Text = L("Reanudar presencia", "Resume presence");
        trayResume.Enabled = paused;
        trayDiscreet.Text = L("Modo discreto (Solo juego)", "Discreet mode (Game only)");
        trayDiscreet.Checked = preferences.Features.DiscordMode == "private";
        trayHideDest.Text = L("Ocultar destino en Discord", "Hide destination on Discord");
        trayHideDest.Checked = privateDestination;
        trayDemo.Text = demoUntil > DateTimeOffset.UtcNow
            ? L("Detener demo", "Stop demo")
            : L("Probar presencia (Demo 1m)", "Test presence (1m Demo)");
        trayDataDir.Text = L("Abrir carpeta de datos", "Open data folder");
        trayExit.Text = L("Salir", "Quit");
    }

    private string CurrentGamePhaseLabel()
    {
        if (demoUntil > DateTimeOffset.UtcNow) return "Demo";
        if (!gameRunning) return L("Cerrado", "Closed");
        if (liveSnapshot is null) return L("Esperando partida", "Waiting for session");
        if (liveSnapshot.Paused) return L("En pausa", "Paused");
        if (liveSnapshot.Coach) return liveSnapshot.OnJob ? L("Ruta de autobús", "Coach route") : L("Autobús libre", "Coach free drive");
        return liveSnapshot.OnJob ? L("En entrega", "On delivery") : L("Conducción libre", "Free driving");
    }

    private string CurrentDiscordStatusLabel()
    {
        if (preferences.Features.DiscordMode == "private") return L("Discreto", "Discreet");
        if (PublishingPaused(DateTimeOffset.UtcNow)) return L("Pausado", "Paused");
        if (!preferences.Sharing || privateForSession || privateUntil > DateTimeOffset.UtcNow) return L("Oculto", "Hidden");
        if (!discordReady) return discordWasReady ? L("Reconectando…", "Reconnecting…") : L("Abre Discord de escritorio", "Open Discord desktop");
        if (lastSent is null) return L("En espera", "Standby");
        return discordConfirmed ? L("Actividad aceptada", "Activity accepted") : L("Sincronizando…", "Syncing…");
    }

    private void PauseForMinutes(int minutes)
    {
        demoUntil = null;
        pauseUntilNextJob = false;
        pauseUntil = DateTimeOffset.UtcNow.AddMinutes(Math.Clamp(minutes, 1, 240));
        publishImmediately = true;
        RefreshPresence();
    }

    private void ResumeSharing()
    {
        pauseUntil = null;
        pauseUntilNextJob = false;
        privateForSession = false;
        privateUntil = null;
        if (!preferences.Sharing)
            SavePreferences(preferences with { Sharing = true });
        else
        {
            publishImmediately = true;
            RefreshPresence();
        }
    }

    private void ToggleDiscreetMode()
    {
        var nextMode = preferences.Features.DiscordMode == "private" ? "normal" : "private";
        SwitchDiscordProfile(nextMode);
    }

    private void ToggleDemoMode(string scenario)
    {
        if (demoUntil > DateTimeOffset.UtcNow && demoScenario == scenario)
        {
            demoUntil = null;
        }
        else
        {
            demoScenario = scenario is "roam" or "job" or "coach" or "paused" ? scenario : "job";
            demoUntil = DateTimeOffset.UtcNow.AddMinutes(1);
        }
        publishImmediately = true;
        RefreshPresence();
    }

    private void SwitchDiscordProfile(string key)
    {
        if (key == preferences.Features.DiscordMode) return;
        var profiles = new Dictionary<string, DiscordProfile>(preferences.Features.DiscordProfiles ?? []);
        var current = DiscordProfile.Capture(preferences);
        profiles[preferences.Features.DiscordMode] = current;
        var selected = profiles.GetValueOrDefault(key) ?? current;
        var updated = selected.Apply(preferences);
        SavePreferences(updated with { Options = updated.Features with { DiscordMode = key, DiscordProfiles = profiles } });
    }

    private void ToggleSharing()
    {
        if (PublishingPaused(DateTimeOffset.UtcNow) || privateForSession || privateUntil > DateTimeOffset.UtcNow)
        {
            ResumeSharing();
            return;
        }
        SavePreferences(preferences with { Sharing = !preferences.Sharing });
    }

    private void ToggleDestinationPrivacy()
    {
        privateDestination = !privateDestination;
        publishImmediately = true;
        RefreshPresence();
    }

    private void RefreshPresence()
    {
        using var measurement = EngineMetrics.Measure(EngineMetrics.PollTime);
        var now = Environment.TickCount64;
        journal.PollSave(now);
        var utcNow = DateTimeOffset.UtcNow;
        var ready = discordReady;
        var observedProcess = FindGameProcessId();
        var running = observedProcess.HasValue;
        if (observedProcess != gameProcessId)
        {
            gameProcessId = observedProcess;
            telemetryReader.Reset();
            rollingRecording.Clear();
            drivingActivity.Reset();
            journal.Observe(null, utcNow, now);
            if (gameProcessId.HasValue && recordingAuto) FinishRecording();
            ResetLocation(false);
            sessionStarted = null;
            activityStarted = null;
            activityKey = null;
            lastGoodTelemetryAt = 0;
            privateForSession = false;
        }
        gameRunning = running;
        TrackSessionProcess(observedProcess, utcNow, now);
        if (running) WatchGamePhotos();
        if (running) sessionStarted ??= DateTime.UtcNow;
        else { sessionStarted = null; privateForSession = false; }

        if (!preferences.Features.ObsBrowser && overlay is not null)
        {
            overlay.Dispose();
            overlay = null;
        }
        try { StartOverlay(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Net.Sockets.SocketException) { }

        RunScheduledBackup();
        if (!running) restartNeeded = false;
        if (now >= nextGameCheck && (!gamePrepared || !SteamLocator.IsValidGamePath(gamePath))) DiscoverGame();

        TelemetrySnapshot? telemetry = null;
        string? readError = null;
        if (running && !preferences.ReaderDisabled)
        {
            telemetryReader.TryRead(out telemetry, out readError, out var detectedRevision);
            if (detectedRevision.HasValue) lastRevision = detectedRevision;
        }
        else
        {
            telemetryReader.Reset();
            lastRevision = null;
        }
        readerError = readError;

        var frozen = telemetry is not null && !IsFresh(telemetry, now);
        if (frozen)
        {
            telemetryReader.Reset();
            telemetry = null;
        }
        if (!running || frozen || telemetry is null && now - lastGoodTelemetryAt > 4500) ResetLocation(running);
        if (telemetry is not null)
        {
            lastGoodTelemetryAt = now;
            lastRevision = telemetry.PluginRevision;
        }

        liveSnapshot = telemetry;
        var manoeuvre = drivingActivity.Observe(telemetry, now);
        var gameScreen = DetectGameScreen(running, telemetry, now);
        var nearby = telemetry is null ? null : TrackCity(cities.FindNearby(telemetry.X, telemetry.Z));
        var priorCountry = currentCountry;
        if (telemetry is not null && !telemetry.Paused) TrackCountry(cities.FindCountry(telemetry.X, telemetry.Z), now);
        var boundary = priorCountry is not null && priorCountry != currentCountry && countrySamples >= 3 ? currentCountry : null;

        var options = preferences.Features.Automation;
        var previousRemaining = lastRemaining;
        UpdateLiveNotices(telemetry, ready);
        var routeAdjustment = routeRecalculated && previousRemaining.HasValue && telemetry?.RemainingKm is { } changed
            ? changed - previousRemaining : null;
        var ending = journal.Observe(!options.LogJourneys || telemetry?.Coach == true ? null : telemetry, utcNow, now,
            countrySamples >= 3 ? currentCountry : null, routeAdjustment, options.KeepJournalLocations);
        var sessionEnding = journal.ObserveDrive(options.LogJourneys ? telemetry : null, utcNow, now,
            preferences.Features.JournalFreeDrive, running && options.LogJourneys, options.KeepJournalLocations);

        if (pauseUntilNextJob && JourneyIdentity.Freight(telemetry) is { } next && next != pauseJob)
        {
            pauseUntilNextJob = false;
            publishImmediately = true;
        }
        UpdateRecording(telemetry, ending ?? (sessionEnding?.JourneyType == "coach" ? sessionEnding : null), now, boundary);
        if (!running || replayOpen || preferences.ReaderDisabled) rollingRecording.Clear();
        else rollingRecording.Observe(telemetry, now, Math.Max(options.BufferSeconds, options.RecordingLeadSeconds),
            routeRecalculated ? "route_changed" : boundary is not null ? $"border:{boundary}" : null);

        sessionReport?.Observe(telemetry, ending ?? sessionEnding, now);
        if (ending is not null) completedTrip = ending;
        else if (telemetry?.OnJob == true) completedTrip = null;

        var demoActive = demoUntil > utcNow;
        if (demoUntil is not null && !demoActive) demoUntil = null;
        if (pauseUntil is not null && pauseUntil <= utcNow) pauseUntil = null;

        var simulated = demoActive || replayOpen;
        var trip = demoActive ? demoScenario switch
        {
            "paused" => SampleFreight with { Paused = true },
            "roam" => SampleRoam,
            "coach" => SampleCoach,
            _ => SampleFreight
        } : telemetry;

        var displayedCity = demoActive ? (demoScenario switch { "roam" => "Madrid", "coach" => "Chambéry", _ => "Drammen" }) : nearby;
        var country = demoActive ? (demoScenario switch { "roam" => "ES", "coach" => "FR", _ => "NO" }) : currentCountry;
        var presenceSettings = PresencePrivacy.Apply(options.ApplyDiscordRule(preferences, trip), trip?.OnJob, privateDestination);
        var pauseActive = PublishingPaused(utcNow);
        var sharing = preferences.Sharing && !privateForSession && !(privateUntil > utcNow) && !pauseActive;
        var discordEnglish = presenceSettings.DiscordLanguage == "en";
        var coachArtwork = trip?.Coach == true || (!simulated && trip is null && gameScreen.HasValue && lastVehicleWasCoach);

        var freshDetails = simulated || telemetry is not null && now - lastFrameAt <= 6000;
        var publicTrip = trip is not null && !freshDetails
            ? trip with { RouteDistanceMeters = 0, RouteSeconds = 0, Signals = null } : trip;
        var presence = !simulated && gameScreen is { } screen
            ? new PresenceText(PresenceFormatter.ScreenTitle(screen, coachArtwork, discordEnglish), DiscordIdentity.ActivityName)
            : publicTrip is null ? null : PresenceFormatter.Format(publicTrip, preferences.Features.DiscordMode == "stream" ? null : displayedCity, presenceSettings, country);

        UpdateActivity(telemetry);
        if (presence is not null)
        {
            var canImage = preferences.ActivityImage && preferences.Features.DiscordMode != "private";
            var canTimer = preferences.ActivityTimer && preferences.Features.DiscordMode != "private";
            presence = presence with
            {
                Details = demoActive ? "Demo · " + presence.Details : presence.Details,
                Started = canTimer ? (demoActive ? demoUntil?.UtcDateTime.AddMinutes(-5) : preferences.Features.SessionTimer ? sessionStarted : activityStarted) : null,
                Image = canImage ? SelectActivityArtwork(DiscordIdentity.ImageFor(presenceSettings.SharesCountry ? country : null, true, discordEnglish, coachArtwork), coachArtwork) : null
            };
        }

        // Update OBS overlay (never sends demo/replay data to OBS)
        var obsVisibility = options.ObsShareRoute.HasValue || options.ObsShareDistance.HasValue
            ? PresencePrivacy.Apply(preferences with
            {
                ShowRoute = options.ObsShareRoute ?? preferences.ShowRoute,
                ShowDistance = options.ObsShareDistance ?? preferences.ShowDistance,
                Options = preferences.Features with { DiscordMode = "normal" }
            }, liveSnapshot?.OnJob, privateDestination)
            : PresencePrivacy.Apply(preferences, liveSnapshot?.OnJob, privateDestination);
        var obsRemaining = liveSnapshot?.RemainingKm is { } obsKm ? AppOptions.Distance(obsKm, preferences.Features.Miles) : "";
        var obsIdle = liveSnapshot?.Paused == true ? L("En pausa", "Paused") : L("Sin ruta activa", "No active route");
        var (obsRoute, obsDist) = PresencePrivacy.Overlay(obsVisibility, liveSnapshot, sharing && !simulated && preferences.Features.DiscordMode != "private", obsIdle, freshDetails ? obsRemaining : "");
        var obsHasSamples = sharing && !simulated && freshDetails && liveSnapshot is { Paused: false }
            && !privateDestination && preferences.Features.DiscordMode != "private";
        overlay?.Update(obsRoute, obsDist, preferences.Features,
            obsHasSamples && options.ObsShareProgress ? liveSnapshot?.Progress : null,
            obsHasSamples && options.ObsShareFuel ? liveSnapshot?.Truck?.FuelPercent : null,
            obsHasSamples && options.ObsShareEta && obsVisibility.ShowRoute ? liveSnapshot?.ArrivalTime : null);

        timer.Interval = !Visible && preferences.Features.LowPower && trip?.OnJob != true && recording is null && !preferences.Features.AutoRecord ? 4000 : 1500;

        // The explicit demo remains labeled and obeys the same publishing and replay restrictions.
        var outgoing = PresencePublication.Select(presence, replayOpen, sharing && options.SharesJourney(trip), discordReady);
        if (outgoing is not null && !simulated && gameScreen is null && freshDetails && telemetry is not null)
            outgoing = PresenceFormatter.DescribePhase(outgoing, telemetry, manoeuvre, presenceSettings);
        var transientReadFailure = running && telemetry is null && !frozen && now - lastGoodTelemetryAt <= 4500
            && !simulated && sharing && discordReady && !preferences.ReaderDisabled && lastSent is not null && !publishImmediately
            && options.JourneyRules is null;

        if (!(outgoing is null && transientReadFailure))
        {
            if (outgoing is null || publishImmediately)
            {
                presenceTimer.Stop();
                pendingPresence = null;
                Publish(outgoing);
            }
            else if (publication.NeedsSending(outgoing, Volatile.Read(ref connectionGeneration)))
            {
                pendingPresence = outgoing;
                if (!presenceTimer.Enabled) presenceTimer.Start();
            }
            else if (pendingPresence is not null)
            {
                presenceTimer.Stop();
                pendingPresence = null;
            }
            publishImmediately = false;
        }

        UpdateLatestSnapshot(trip, presence, running, ready, sharing, demoActive, displayedCity, country, gameScreen, coachArtwork);
        BroadcastState();

        var tip = $"ETS2 Presence · {CurrentGamePhaseLabel()}";
        if (tip != lastTrayTip)
        {
            lastTrayTip = tip;
            tray.Text = tip.Length > 63 ? tip[..63] : tip;
        }
    }

    private void DiscoverGame()
    {
        nextGameCheck = Environment.TickCount64 + 15_000;
        try
        {
            var detected = SteamLocator.IsValidGamePath(preferences.GamePath) ? preferences.GamePath : SteamLocator.FindGame();
            if (detected != gamePath || (!gamePrepared && setupError is null)) PrepareGame(detected);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetSetupError(L("No se pudo leer la biblioteca de Steam. Usa Localizar ETS2.", "Could not read the Steam library. Use Locate ETS2."), true);
        }
    }

    private void PrepareGame(string? path)
    {
        gamePath = path;
        setupError = null;
        if (preferences.ReaderDisabled)
        {
            gamePrepared = true;
            canLocateGame = path is null;
            return;
        }
        canLocateGame = false;
        if (path is null)
        {
            SetSetupError(L("ETS2 no aparece en Steam. Selecciona su carpeta.", "ETS2 was not found in Steam. Select its folder."), true);
            return;
        }
        try
        {
            restartNeeded = PluginInstaller.Prepare(path) && IsGameRunning();
            gamePrepared = true;
        }
        catch (UnauthorizedAccessException)
        {
            SetSetupError(L("Windows protegió la carpeta de ETS2. Abre esta app como administrador para prepararla.", "Windows protected the ETS2 folder. Run this app as administrator to prepare it."), false);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or InvalidDataException)
        {
            SetSetupError(ex.Message, !SteamLocator.IsValidGamePath(path));
        }
    }

    private void SetSetupError(string message, bool allowBrowse)
    {
        gamePrepared = false;
        setupError = message;
        canLocateGame = allowBrowse;
    }

    private void LoadCatalog()
    {
        var path = string.IsNullOrWhiteSpace(preferences.CityCatalog)
            ? null : Path.Combine(TripJournal.DataFolder, "catalogs", preferences.CityCatalog);
        if (path is not null && File.Exists(path))
        {
            try
            {
                using var stream = File.OpenRead(path);
                cities = new CityLookup(stream);
                activeCatalog = Path.GetFileName(path);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
            {
                settingsError = L("No se pudo leer el catálogo personalizado. Se usa el incluido.", "Could not read the custom catalog. Using built-in catalog.");
            }
        }
        using var builtIn = AppResources.Open("cities_default.json");
        cities = new CityLookup(builtIn);
        activeCatalog = null;
    }

    private bool SavePreferences(AppSettings updated)
    {
        try
        {
            var driverChanged = !string.Equals(preferences.DriverProfile, updated.DriverProfile, StringComparison.OrdinalIgnoreCase);
            TripJournal? replacement = null;
            if (driverChanged)
            {
                if (recording is not null) FinishRecording();
                journal.ObserveDrive(null, DateTimeOffset.UtcNow, Environment.TickCount64, false, false);
                journal.Flush();
                replacement = new TripJournal(LocalData.JournalPath(updated.DriverProfile), backgroundSaves: true);
                if (journal.Error is not null || replacement.Error is not null) throw new IOException("Cannot switch the journal.");
                var profiles = new Dictionary<string, DriverEngineProfile>(preferences.DriverEngineProfiles ?? [], StringComparer.OrdinalIgnoreCase);
                profiles[preferences.DriverProfile] = DriverEngineProfile.Capture(preferences);
                var driver = profiles.GetValueOrDefault(updated.DriverProfile);
                updated = (driver ?? DriverEngineProfile.Capture(preferences)).Apply(updated) with { DriverEngineProfiles = profiles };
            }
            updated.Save();
            if (replacement is not null)
            {
                journal = replacement;
                completedTrip = null;
                activityKey = null;
                rollingRecording.Clear();
                sessionReport = null;
            }
            var channelChanged = preferences.PreviewUpdates != updated.PreviewUpdates;
            var catalogChanged = preferences.CityCatalog != updated.CityCatalog;
            var readerChanged = preferences.ReaderDisabled != updated.ReaderDisabled;
            publishImmediately = true;
            preferences = updated;
            if (catalogChanged) LoadCatalog();
            if (readerChanged)
            {
                gamePrepared = false;
                setupError = null;
                nextGameCheck = 0;
            }
            if (channelChanged)
            {
                availableUpdate = null;
                _ = RefreshUpdateAsync();
            }
            settingsError = null;
            RegisterPrivacyShortcut();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!updated.Sharing && preferences.Sharing)
            {
                preferences = preferences with { Sharing = false };
                publishImmediately = true;
                settingsError = L("Publicación pausada. Windows impidió guardar la pausa.", "Publishing paused. Windows could not save the pause.");
            }
            else settingsError = L("Windows no permitió guardar tus preferencias.", "Windows did not allow saving your settings.");
            RefreshPresence();
            return false;
        }
        RefreshPresence();
        return true;
    }

    private void Publish(PresenceText? presence)
    {
        if (!publication.ShouldSend(presence, Volatile.Read(ref connectionGeneration))) return;
        if (presence is not null) Interlocked.Exchange(ref lastDiscordPublication, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        Interlocked.Exchange(ref lastDiscordAcknowledgement, 0);
        lastSent = presence;
        discordConfirmed = false;
        if (presence is null) discord.ClearPresence();
        else discord.SetPresence(new RichPresence
        {
            Details = presence.Details,
            State = presence.State,
            Assets = presence.Image is { } image ? new Assets
            {
                LargeImageKey = image,
                LargeImageText = DiscordIdentity.ActivityName
            } : null,
            Timestamps = presence.Started is { } start ? new Timestamps { Start = start } : null
        });
    }

    private string SelectActivityArtwork(string requested, bool coach)
    {
        if (demoUntil > DateTimeOffset.UtcNow || replayOpen) return requested;
        var now = Environment.TickCount64;
        if (activityArtworkChecks.TryGetValue(requested, out var known) && now < known.Until)
        {
            if (known.Status != ArtworkAvailability.Missing) return requested;
            return ArtworkProbe.Select(requested, DiscordIdentity.ImageFor(null, coach: coach), known.Status);
        }
        if (artworkChecksPending.Add(requested)) _ = CheckActivityArtworkAsync(requested);
        return requested;
    }

    private async Task CheckActivityArtworkAsync(string uri)
    {
        try
        {
            var status = await ArtworkProbe.CheckAsync(previewClient, uri, lifetime.Token);
            if (IsDisposed || lifetime.IsCancellationRequested) return;
            var previous = activityArtworkChecks.TryGetValue(uri, out var cached) ? cached.Status : ArtworkAvailability.Unknown;
            if (activityArtworkChecks.Count >= 128) activityArtworkChecks.Clear();
            activityArtworkChecks[uri] = (status, Environment.TickCount64 + ArtworkProbe.RetryAfter(status));
            if (status == ArtworkAvailability.Missing || previous == ArtworkAvailability.Missing && status != previous)
            {
                publishImmediately = true;
                if (IsHandleCreated) BeginInvoke(RefreshPresence);
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        finally { artworkChecksPending.Remove(uri); }
    }

    private long lastDiscordPublication;
    private string? GetDiagnosticsSummary(bool running) => null;

    private void UpdateLiveNotices(TelemetrySnapshot? telemetry, bool discordConnected)
    {
        if (telemetry is { OnJob: true, Paused: false } && telemetry.RemainingKm is { } remaining && telemetry.ArrivalTime is not null)
        {
            var key = JourneyIdentity.Current(telemetry);
            if (key is not null && key == lastRouteKey && lastRemaining.HasValue && lastEta.HasValue)
            {
                if (Math.Abs(remaining - lastRemaining.Value) >= 8 || Math.Abs(telemetry.RouteSeconds - lastEta.Value) >= 300)
                {
                    etaDeltaMinutes = (telemetry.RouteSeconds - lastEta.Value) / 60d;
                    routeChangedUntil = Environment.TickCount64 + 25_000;
                    routeRecalculated = true;
                    stableRouteSamples = 0;
                }
                else
                {
                    routeRecalculated = false;
                    if (stableRouteSamples < 3) stableRouteSamples++;
                }
            }
            else
            {
                lastRouteKey = key;
                etaDeltaMinutes = null;
                routeChangedUntil = 0;
                routeRecalculated = false;
                stableRouteSamples = 0;
            }
            lastRemaining = remaining;
            lastEta = telemetry.RouteSeconds;
        }
        else
        {
            lastRemaining = null;
            lastEta = null;
            lastRouteKey = null;
            etaDeltaMinutes = null;
            routeChangedUntil = 0;
            routeRecalculated = false;
            stableRouteSamples = 0;
        }

        if (preferences.Features.ReconnectNotice && !connectedBefore && discordConnected) connectedBefore = true;
        else if (preferences.Features.ReconnectNotice && connectedBefore && discordConnected && discordWasReady && lastDiscordError is null && lastDiscordPublication == 0)
            ShowStatusToast(L("Discord reconectado", "Discord reconnected"));

        if (telemetry?.Signals is { RestMinutes: > 0 and <= 45 } && !restAlerted && AlertsAllowed(telemetry))
        {
            restAlerted = true;
            tray.ShowBalloonTip(4000, "ETS2 Discord Presence", L("Descanso obligatorio próximo en ETS2.", "Rest stop coming due in ETS2."), ToolTipIcon.Info);
        }
        else if (telemetry?.Signals is { RestMinutes: > 60 } or null)
        {
            restAlerted = false;
        }

        var liveFuel = telemetry?.Truck?.FuelPercent;
        var liveTruck = telemetry?.Truck is { } cur ? $"{cur.Brand}|{cur.Model}" : null;
        if (liveTruck is not null && liveTruck != fuelTruck) { fuelTruck = liveTruck; fuelAlerted = false; }
        var threshold = preferences.FuelThreshold;
        if (threshold != previousFuelThreshold || liveFuel is null) lowFuel = false;
        previousFuelThreshold = threshold;
        lowFuel = threshold > 0 && liveFuel is { } lvl && lvl < threshold + 3 && (lowFuel || lvl <= threshold);
        if (telemetry is { Paused: false } && lowFuel && !fuelAlerted && AlertsAllowed(telemetry))
        {
            fuelAlerted = true;
            tray.ShowBalloonTip(4500, L("Combustible bajo", "Low fuel"), L("Busca una estación en ETS2.", "Look for a fuel station in ETS2."), ToolTipIcon.Warning);
        }
        if (threshold <= 0 || liveFuel >= threshold + 3) fuelAlerted = false;
    }

    private bool AlertsAllowed(TelemetrySnapshot? trip) => preferences.Features.AlertMode switch
    {
        "always" => false,
        "job" => trip?.OnJob != true,
        _ => true
    };

    private void StartOverlay()
    {
        if (!preferences.Features.ObsBrowser || overlay is not null) return;
        overlay = new BrowserOverlay(Guid.NewGuid().ToString("N")[..12]);
    }

    private void ShowStatusToast(string text)
    {
        lock (toastQueue)
        {
            toastQueue.Add(text);
            if (toastQueue.Count > 10) toastQueue.RemoveAt(0);
        }
        BroadcastState();
    }

    private bool IsFresh(TelemetrySnapshot snapshot, long now)
    {
        if (snapshot.RenderTime != lastFrame) { lastFrame = snapshot.RenderTime; lastFrameAt = now; }
        return now - lastFrameAt <= 12_000;
    }

    private string? TrackCity(string? nearby)
    {
        if (nearby != cityCandidate) { cityCandidate = nearby; citySamples = 1; }
        else if (citySamples < 3) citySamples++;
        if (citySamples == 3) city = cityCandidate;
        return city;
    }

    private void TrackCountry(string? country, long now)
    {
        if (country == currentCountry && country is not null) lastKnownCountryAt = now;
        if (country is null && currentCountry is not null && now - lastKnownCountryAt < 10_000)
        {
            countryCandidate = null;
            countrySamples = 0;
            return;
        }
        if (country != countryCandidate) { countryCandidate = country; countrySamples = 1; }
        else if (countrySamples < 3) countrySamples++;
        if (countrySamples == 3 && currentCountry != countryCandidate) { currentCountry = countryCandidate; lastKnownCountryAt = now; }
    }

    private void ResetLocation(bool running)
    {
        city = cityCandidate = null;
        citySamples = countrySamples = 0;
        currentCountry = countryCandidate = null;
        lastKnownCountryAt = 0;
        if (!running) lastFrame = null;
    }

    private void UpdateActivity(TelemetrySnapshot? trip)
    {
        var key = trip is null ? null : JourneyIdentity.Current(trip) ?? "free";
        if (trip is null && gameRunning) return;
        if (key == activityKey) return;
        activityKey = key;
        var trackedStart = trip is { OnJob: true } ? (trip.Coach ? journal.CoachStarted : journal.ActiveStarted) : null;
        activityStarted = key is null ? null : trackedStart?.UtcDateTime ?? DateTime.UtcNow;
    }

    private static bool IsGameRunning() => FindGameProcessId().HasValue;

    private static int? FindGameProcessId()
    {
        var processes = Process.GetProcessesByName("eurotrucks2");
        try
        {
            return processes.Length == 0 ? null : processes.Min(process => process.Id);
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
    }

    private async Task RefreshUpdateAsync()
    {
        try
        {
            var preview = preferences.PreviewUpdates;
            var release = await DesktopServices.CheckForUpdateAsync(preview, lifetime.Token);
            if (!IsDisposed && preview == preferences.PreviewUpdates)
            {
                availableUpdate = release;
                updateCheckedAt = DateTimeOffset.Now;
                updateCheckFailed = false;
                if (IsHandleCreated) BeginInvoke(BroadcastState);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
        {
            if (!IsDisposed) updateCheckFailed = true;
        }
    }

    private void OpenExternal(string uri)
    {
        try { DesktopServices.Open(uri); }
        catch (Win32Exception) { ShowStatusToast(L("Windows no pudo abrir el enlace.", "Windows could not open the link.")); }
    }

    private void RegisterPrivacyShortcut()
    {
        if (!IsHandleCreated) return;
        if (hotkeyRegistered) UnregisterHotKey(Handle, PrivacyHotkeyId);
        if (pauseHotkeyRegistered) UnregisterHotKey(Handle, PrivacyHotkeyId + 1);
        if (markerHotkeyRegistered) UnregisterHotKey(Handle, PrivacyHotkeyId + 2);
        pauseHotkeyRegistered = preferences.Features.PauseShortcut && RegisterHotKey(Handle, PrivacyHotkeyId + 1, 0x4003, 0x7A);
        markerHotkeyRegistered = recording is not null && RegisterHotKey(Handle, PrivacyHotkeyId + 2, 0x4003, 0x7B);
        var key = preferences.PrivacyShortcut;
        hotkeyRegistered = key is >= 1 and <= 3 && RegisterHotKey(Handle, PrivacyHotkeyId, 0x4003, (uint)(0x76 + key));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        RegisterPrivacyShortcut();
        ApplyDarkTitlebar();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (hotkeyRegistered) UnregisterHotKey(Handle, PrivacyHotkeyId);
        if (pauseHotkeyRegistered) UnregisterHotKey(Handle, PrivacyHotkeyId + 1);
        if (markerHotkeyRegistered) UnregisterHotKey(Handle, PrivacyHotkeyId + 2);
        hotkeyRegistered = pauseHotkeyRegistered = markerHotkeyRegistered = false;
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312)
        {
            var id = m.WParam.ToInt32();
            if (id == PrivacyHotkeyId + 2) { AddRecordingMarker(); return; }
            if (id == PrivacyHotkeyId + 1) { ToggleSharing(); return; }
            if (id == PrivacyHotkeyId) { ToggleDestinationPrivacy(); return; }
        }
        base.WndProc(ref m);
    }

    private void ApplyDarkTitlebar()
    {
        if (!IsHandleCreated) return;
        var dark = 1;
        DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
        var caption = 0x00120D0B; // COLORREF BGR for #0b0d12
        DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));
    }

    private sealed record WindowPlacement(string Monitor, Rectangle LogicalBounds, bool Maximized);

    private static void RememberWindow(Form window, string key)
    {
        var path = Path.Combine(LocalData.Folder, $"placement-{key}.json");
        window.Load += (_, _) =>
        {
            try
            {
                if (!File.Exists(path) || System.Text.Json.JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(path)) is not { } saved) return;
                var monitor = Screen.AllScreens.FirstOrDefault(s => s.DeviceName == saved.Monitor) ?? Screen.FromControl(window);
                var work = monitor.WorkingArea;
                window.Location = new Point(work.X + 16, work.Y + 16);
                var scale = window.DeviceDpi / 96d;
                int Physical(int value) => (int)Math.Round(Math.Clamp(value, -20000, 20000) * scale);
                var w = Math.Clamp(Physical(saved.LogicalBounds.Width), Math.Min(window.MinimumSize.Width, work.Width), work.Width);
                var h = Math.Clamp(Physical(saved.LogicalBounds.Height), Math.Min(window.MinimumSize.Height, work.Height), work.Height);
                window.Bounds = new Rectangle(Math.Clamp(work.X + Physical(saved.LogicalBounds.X), work.Left, work.Right - w),
                    Math.Clamp(work.Y + Physical(saved.LogicalBounds.Y), work.Top, work.Bottom - h), w, h);
                if (saved.Maximized && window.WindowState != FormWindowState.Minimized) window.WindowState = FormWindowState.Maximized;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { }
        };
        window.FormClosed += (_, _) =>
        {
            try
            {
                var bounds = window.WindowState == FormWindowState.Normal ? window.Bounds : window.RestoreBounds;
                var monitor = Screen.FromRectangle(bounds);
                var work = monitor.WorkingArea;
                var scale = 96d / window.DeviceDpi;
                int Logical(int value) => (int)Math.Round(value * scale);
                var saved = new WindowPlacement(monitor.DeviceName, new Rectangle(Logical(bounds.X - work.X),
                    Logical(bounds.Y - work.Y), Logical(bounds.Width), Logical(bounds.Height)), window.WindowState == FormWindowState.Maximized);
                LocalData.WriteFile(path, System.Text.Json.JsonSerializer.Serialize(saved));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        };
    }

    private bool SaveBackup(string file, bool includeRecordings = false, string? skipUnchangedFrom = null)
    {
        if (!LocalData.Backup(file, includeRecordings: includeRecordings, active: recordingPath, skipUnchangedFrom: skipUnchangedFrom)) return false;
        LocalData.WriteFile(BackupStatusFile, DateTimeOffset.UtcNow.ToString("O"));
        Interlocked.Increment(ref backupRevision);
        return true;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint window, int id);
}
