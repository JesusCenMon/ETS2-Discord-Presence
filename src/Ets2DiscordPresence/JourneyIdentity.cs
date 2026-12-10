namespace Ets2DiscordPresence;

internal static class JourneyIdentity
{
    public static string Hash(string key) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)));

    public static string? Freight(TelemetrySnapshot? trip) =>
        trip is { OnJob: true, Coach: false, Signals: { Deadline: > 0 } signals }
        && !string.IsNullOrWhiteSpace(trip.DestinationCity)
            ? $"{signals.Deadline}|{JobCode(trip, signals)}" : null;

    public static string? Current(TelemetrySnapshot? trip) =>
        trip is { Coach: true, OnJob: true, DestinationCity.Length: > 0 }
            ? $"coach|{trip.SourceCity}|{trip.DestinationCity}|{trip.Signals?.DestinationId}" : Freight(trip);

    private static string JobCode(TelemetrySnapshot trip, TripSignals signals) =>
        string.IsNullOrWhiteSpace(signals.JobKey.Replace("|", "", StringComparison.Ordinal))
            ? $"{trip.SourceCity}|{trip.DestinationCity}|{trip.Cargo}" : signals.JobKey;

    public static string DeliveryKey(TripEntry entry)
    {
        if (entry.JobIdentity is { } identity) return identity;
        var parts = entry.Key.Split('|');
        return parts.Length == 9 && parts[1..6].Any(part => part.Length > 0)
            ? Hash(string.Join('|', parts[..6])) : Hash(entry.Key);
    }

    public static bool SameDelivery(TripEntry left, TripEntry right) =>
        left.Id == right.Id || left.Key == right.Key || DeliveryKey(left) == DeliveryKey(right);

    public static string? Transport(TripSignals? before, TripSignals? after)
    {
        if (before is null || after is null) return null;
        if (before.Train != after.Train) return "train";
        return before.Ferry != after.Ferry ? "ferry" : null;
    }
}
