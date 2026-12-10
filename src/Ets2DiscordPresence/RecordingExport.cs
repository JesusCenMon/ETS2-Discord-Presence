using System.Text.Json;

namespace Ets2DiscordPresence;

internal static class RecordingExport
{
    public static IEnumerable<RecordedFrame> WithoutPersonalData(IEnumerable<RecordedFrame> frames)
    {
        foreach (var frame in frames)
        {
            var trip = frame.Trip;
            yield return new(frame.ElapsedMs, trip is null ? null :
                new TelemetrySnapshot(trip.Paused, trip.OnJob, "", "", "", 0, 0, 0, trip.PluginRevision,
                    Signals: trip.Signals is { } signals
                        ? new TripSignals(0, 0, false, false, signals.Loaded, signals.Ferry, signals.Refueling,
                            signals.ParkBrake, signals.Speed, 0, 0, 0, "", Train: signals.Train)
                        : null, Coach: trip.Coach),
                Event: frame.Event is "route_changed" or "pickup" or "delivery" or "fuel" or "ferry" or "train" or "rest" ? frame.Event : null);
        }
    }

    public static void GeoJson(string output, IReadOnlyList<RecordedFrame> frames)
    {
        var segments = new List<double[][]>();
        var points = new List<double[]>();
        RecordedFrame? previous = null;
        foreach (var frame in frames)
        {
            var trip = frame.Trip;
            if (trip is null || trip.Paused || Project(trip.X, trip.Z) is not { } coordinate)
            {
                CloseSegment();
                previous = null;
                continue;
            }
            if (previous?.Trip is { } before && (frame.ElapsedMs - previous.ElapsedMs > 6000
                || trip.GameMinutes < before.GameMinutes || JourneyIdentity.Transport(before.Signals, trip.Signals) is not null
                || Math.Abs(trip.X - before.X) + Math.Abs(trip.Z - before.Z) > 1500))
                CloseSegment();

            if (points.Count == 0 || !points[^1].SequenceEqual(coordinate)) points.Add(coordinate);
            previous = frame;
        }
        CloseSegment();
        if (segments.Count == 0) throw new InvalidDataException("The recording has no continuous track.");
        LocalData.WriteFile(output, stream => JsonSerializer.Serialize(stream, new
        {
            type = "FeatureCollection",
            features = new[] { new
            {
                type = "Feature",
                properties = new { source = "ETS2", approximate = true },
                geometry = new { type = "MultiLineString", coordinates = segments }
            } }
        }));

        void CloseSegment()
        {
            if (points.Count > 1) segments.Add(points.ToArray());
            points.Clear();
        }
    }

    private const double Radians = Math.PI / 180;
    private static readonly double Cone = Math.Log(Math.Cos(37 * Radians) / Math.Cos(65 * Radians))
        / Math.Log(Tangent(65 * Radians) / Tangent(37 * Radians));
    private static readonly double ConeScale = Math.Cos(37 * Radians) * Math.Pow(Tangent(37 * Radians), Cone) / Cone;
    private static readonly double OriginRadius = ConeScale / Math.Pow(Tangent(50 * Radians), Cone);
    private static double Tangent(double latitude) => Math.Tan(Math.PI / 4 + latitude / 2);

    internal static double[]? Project(double worldX, double worldZ)
    {
        if (!double.IsFinite(worldX) || !double.IsFinite(worldZ) || Math.Abs(worldX) > 600_000 || Math.Abs(worldZ) > 600_000)
            return null;
        var x = worldX - 16660;
        var z = worldZ - 4150;
        // The UK sectors use a different map scale. GeoJSON remains approximate, especially with map mods.
        var column = Math.Floor(worldX / 4000);
        var row = Math.Floor(worldZ / 4000);
        if (column <= -8 && row is >= -14 and <= -2 && (column < -8 || row < -2))
        {
            x = (x - 15550) * .75;
            z = (z - 2750) * .75;
        }
        var east = x * .0001729241463 * Radians;
        var north = OriginRadius + z * .000171570875 * Radians;
        var radius = Math.Sqrt(east * east + north * north);
        var latitude = 2 * Math.Atan(Math.Pow(ConeScale / radius, 1 / Cone)) - Math.PI / 2;
        var longitude = 15 + Math.Atan2(east, north) / (Cone * Radians);
        return [longitude, latitude / Radians];
    }
}
