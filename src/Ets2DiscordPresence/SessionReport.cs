using System.Text.Json;

namespace Ets2DiscordPresence;

internal sealed class SessionReport(int processId, DateTimeOffset started, long startTick)
{
    public int ProcessId { get; } = processId;
    private TelemetrySnapshot? previous;
    private long previousAt;
    private double km;
    private double moving;
    private double stopped;
    private int deliveries;
    private int cancellations;
    private long revenue;
    public bool HasTelemetry { get; private set; }

    public void Observe(TelemetrySnapshot? trip, TripEntry? completed, long now)
    {
        HasTelemetry |= trip is not null;
        if (completed is { Result: "delivered" })
        {
            deliveries++;
            revenue += completed.Revenue ?? 0;
        }
        if (completed is { Result: "cancelled" }) cancellations++;
        if (trip is { Paused: false, Signals: { } signals } && previous is { Paused: false, Signals: { } old })
        {
            var delta = signals.Odometer - old.Odometer;
            var elapsed = now - previousAt;
            if (TripJournal.ValidInterval(previous, trip, delta, elapsed))
            {
                km += delta;
                if (Math.Abs(signals.Speed) > .25f) moving += elapsed / 1000d;
                else stopped += elapsed / 1000d;
            }
        }
        previous = trip;
        previousAt = now;
    }

    public void Save(string folder, DateTimeOffset ended, long now)
    {
        if (!HasTelemetry) return;
        var file = Path.Combine(folder, "sessions", $"ETS2-{started:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.json");
        LocalData.WriteFile(file, output => JsonSerializer.Serialize(output, new
        {
            Version = 1, Started = started, Ended = ended, Seconds = (now - startTick) / 1000d,
            ObservedKm = km, MovingSeconds = moving, StoppedSeconds = stopped, Deliveries = deliveries,
            Cancellations = cancellations, Revenue = revenue
        }));
    }
}
