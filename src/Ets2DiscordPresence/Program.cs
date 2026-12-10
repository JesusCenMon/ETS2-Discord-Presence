namespace Ets2DiscordPresence;

internal static class Program
{
    internal const string InstanceMutex = @"Local\ETS2DiscordPresence.Instance";

    [STAThread]
    private static void Main(string[] args)
    {
        var start = System.Diagnostics.Stopwatch.GetTimestamp();
        if (args.Contains("--self-test") || args.Contains("--diagnostics-json"))
        {
            Environment.ExitCode = StartupDiagnostics.Run(args);
            return;
        }
        if (AppUpdater.HandleWorker(args)) return;
        if (args.FirstOrDefault() == "--engine")
        {
            Environment.ExitCode = EngineCommands.Run(args[1..]);
            return;
        }

        var allowMulti = args.Contains("--multi");
        EventWaitHandle? signal = null;
        Mutex? instance = null;
        if (!allowMulti)
        {
            signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ETS2DiscordPresence.Show");
            instance = new Mutex(true, InstanceMutex, out var first);
            if (!first)
            {
                signal.Set();
                signal.Dispose();
                instance.Dispose();
                return;
            }
        }

        try
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using var font = new Font("Segoe UI", 9);
            Application.SetDefaultFont(font);
            try { _ = LocalData.RecoverInterruptedRestore(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
            {
                MessageBox.Show("Could not recover the ETS2 data restore. Check the backups folder and reopen the app.\n" + ex.Message,
                    "ETS2 Discord Presence", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Application.SetColorMode(SystemColorMode.Dark);

            var startMinimized = args.Contains("--minimized") || args.Contains("--tray");
            using var window = new MainForm(startMinimized, () => AppUpdater.ConfirmStartup(args), localControl: !allowMulti);
            _ = window.Handle;
            RegisteredWaitHandle? activation = null;
            if (signal is not null)
            {
                activation = ThreadPool.RegisterWaitForSingleObject(signal, (_, _) =>
                {
                    if (!window.IsDisposed && window.IsHandleCreated)
                    {
                        try { window.BeginInvoke(window.RestoreWindow); }
                        catch (InvalidOperationException) { }
                    }
                }, null, Timeout.Infinite, executeOnlyOnce: false);
            }
            window.Shown += (_, _) => EngineMetrics.StartupTime.Record(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            try { Application.Run(window); }
            finally { activation?.Unregister(null); }
        }
        finally
        {
            signal?.Dispose();
            instance?.Dispose();
        }
    }
}
