namespace Ets2DiscordPresence;

internal sealed class RollingRecording
{
    private const int MaximumSeconds = 900;
    private const int MinimumIntervalMs = 500;
    private readonly Queue<RecordedFrame> samples = new();

    public void Observe(TelemetrySnapshot? snapshot, long now, int seconds, string? eventKind)
    {
        seconds = Math.Clamp(seconds, 0, MaximumSeconds);
        if (seconds == 0) { Clear(); return; }
        DropBefore(now - seconds * 1000L);
        if (samples.TryPeek(out _) && now - lastAt < MinimumIntervalMs && eventKind is null) return;
        if (samples.Count >= MaximumSeconds * 3) samples.Dequeue();
        if (snapshot is null && lastWasMissing) return;
        samples.Enqueue(new(now, snapshot, Event: eventKind));
        lastAt = now;
        lastWasMissing = snapshot is null;
    }

    private long lastAt;
    private bool lastWasMissing = true;

    public (long Start, RecordedFrame[] Frames)? Slice(long now, int seconds)
    {
        if (seconds <= 0) return null;
        var floor = now - Math.Min(seconds, MaximumSeconds) * 1000L;
        var frames = samples.Where(frame => frame.ElapsedMs >= floor).ToArray();
        if (!frames.Any(frame => frame.Trip is not null)) return null;
        var start = frames[0].ElapsedMs;
        return (start, frames.Select(frame => frame with { ElapsedMs = frame.ElapsedMs - start }).ToArray());
    }

    public void Clear()
    {
        samples.Clear();
        lastAt = 0;
        lastWasMissing = true;
    }

    private void DropBefore(long floor)
    {
        while (samples.TryPeek(out var frame) && frame.ElapsedMs < floor) samples.Dequeue();
    }
}
