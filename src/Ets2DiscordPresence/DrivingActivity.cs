namespace Ets2DiscordPresence;

internal sealed class DrivingActivity
{
    private TelemetrySnapshot? previous;
    private long previousAt;
    private string? eventKind;
    private long eventUntil;

    public string? Observe(TelemetrySnapshot? trip, long now)
    {
        if (trip?.Signals is not { } signals)
        {
            Reset();
            return null;
        }
        if (trip != previous || trip.RenderTime == 0)
        {
            if (previous?.Signals is { } old && now - previousAt is > 0 and <= 6000 && !trip.Paused)
            {
                if (JourneyIdentity.Transport(old, signals) is { } transport)
                {
                    eventKind = transport;
                    eventUntil = now + 20_000;
                }
                else if (eventUntil <= now && (long)trip.GameMinutes - previous.GameMinutes >= 120
                    && signals.RestMinutes > old.RestMinutes + 120 && Math.Abs(signals.Speed) <= .25
                    && Math.Abs(old.Speed) <= .25)
                {
                    eventKind = "rest";
                    eventUntil = now + 15_000;
                }
            }
            previous = trip;
            previousAt = now;
        }
        if (trip.Paused) return null;
        if (signals.Refueling) return "fuel";
        return eventUntil > now ? eventKind : null;
    }

    public void Reset()
    {
        previous = null;
        eventKind = null;
        eventUntil = 0;
        previousAt = 0;
    }
}
