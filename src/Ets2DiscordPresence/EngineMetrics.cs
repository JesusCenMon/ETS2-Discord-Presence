using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Ets2DiscordPresence;

internal static class EngineMetrics
{
    private static readonly Meter Meter = new("ETS2DiscordPresence");
    internal static readonly Histogram<double> PollTime = Meter.CreateHistogram<double>("ets2.poll.duration", "ms");
    internal static readonly Histogram<double> TelemetryTime = Meter.CreateHistogram<double>("ets2.telemetry.duration", "ms");
    internal static readonly Histogram<double> SnapshotTime = Meter.CreateHistogram<double>("ets2.snapshot.duration", "ms");
    internal static readonly Histogram<double> JournalWriteTime = Meter.CreateHistogram<double>("ets2.journal.write.duration", "ms");
    internal static readonly Histogram<double> StartupTime = Meter.CreateHistogram<double>("ets2.window.startup.duration", "ms");
    internal static readonly Counter<long> StateBytes = Meter.CreateCounter<long>("ets2.sse.enqueued", "By");
    internal static readonly Counter<long> JournalWriteErrors = Meter.CreateCounter<long>("ets2.journal.write.errors");
    internal static readonly UpDownCounter<int> ActiveEventStreams = Meter.CreateUpDownCounter<int>("ets2.sse.connections");

    internal static Measurement Measure(Histogram<double> histogram) => new(histogram);

    internal readonly struct Measurement(Histogram<double> histogram) : IDisposable
    {
        private readonly long started = histogram.Enabled ? Stopwatch.GetTimestamp() : 0;

        public void Dispose()
        {
            if (started != 0) histogram.Record(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }
}
