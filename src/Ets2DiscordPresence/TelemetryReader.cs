using System.IO.MemoryMappedFiles;
using System.Text;

namespace Ets2DiscordPresence;

internal sealed record TelemetrySnapshot(
    bool Paused, bool OnJob, string Cargo, string SourceCity, string DestinationCity,
    double X, double Z, float RouteDistanceMeters, uint PluginRevision,
    ulong RenderTime = 0, uint GameMinutes = 0, float RouteSeconds = 0, uint PlannedDistanceKm = 0,
    TripSignals? Signals = null, TruckInfo? Truck = null, bool Coach = false)
{
    public double? RemainingKm => float.IsFinite(RouteDistanceMeters) && RouteDistanceMeters > 0
        ? RouteDistanceMeters / 1000d : null;

    public int? Progress => OnJob && PlannedDistanceKm > 0 && RemainingKm is { } km && km <= PlannedDistanceKm
        ? Math.Clamp((int)Math.Floor(100 * (1 - km / PlannedDistanceKm)), 0, 99) : null;

    private double? ArrivalGameMinutes => RemainingKm.HasValue && float.IsFinite(RouteSeconds) &&
        RouteSeconds is > 0 and < 604800 ? GameMinutes + Math.Ceiling(RouteSeconds / 60d) : null;

    public string? ArrivalTime => ArrivalGameMinutes is { } eta
        ? TimeSpan.FromMinutes(eta % 1440).ToString(@"hh\:mm") : null;

    public bool? EstimatedLate => OnJob && Signals is { Deadline: > 0 } signals && ArrivalGameMinutes is { } eta
        ? eta > signals.Deadline : null;
}

internal sealed record TruckInfo(string Brand, string Model, float? Litres, float? Capacity, float? RangeKm = null, float? FuelPerKm = null)
{
    public double? FuelPercent => Capacity is > 0 && Litres is >= 0 && Litres <= Capacity
        ? 100d * Litres.Value / Capacity.Value : null;
}

internal sealed record TripSignals(uint Deadline, uint FinishedAt, bool Delivered, bool Cancelled,
    bool Loaded, bool Ferry, bool Refueling, bool ParkBrake, float Speed, float Odometer,
    int RestMinutes, float DeliveredKm, string JobKey, string DestinationId = "", long? Revenue = null,
    bool Train = false, bool Fined = false, long? FineAmount = null,
    float? TruckWear = null, float? CargoDamage = null, float? DeliveredCargoDamage = null,
    string? OriginCompany = null, string? DestinationCompany = null, string? TrailerType = null, long? DeliveredRevenue = null);

internal sealed class TelemetryReader : IDisposable
{
    private const string MapName = @"Local\SCSTelemetry";
    private const int MinimumBytes = 4400;
    private const int LiveBytes = 7560;
    internal const uint ExpectedRevision = 12; // RenCloud scs-sdk-plugin V.1.12.1

    private MemoryMappedFile? mapping;
    private MemoryMappedViewAccessor? view;
    private byte[] frame = new byte[LiveBytes];
    private byte[] previous = new byte[LiveBytes];
    private TelemetrySnapshot? previousSnapshot;
    private bool hasPrevious;
    private long reopenAt;

    public bool TryRead(out TelemetrySnapshot? snapshot, out string? error, out uint? detectedRevision)
    {
        using var measurement = EngineMetrics.Measure(EngineMetrics.TelemetryTime);
        detectedRevision = null;
        snapshot = null;
        error = null;
        try
        {
            var now = Environment.TickCount64;
            if (view is null || now >= reopenAt)
            {
                Reset();
                mapping = MemoryMappedFile.OpenExisting(MapName, MemoryMappedFileRights.Read);
                view = mapping.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
                if (view.Capacity < MinimumBytes) throw new InvalidDataException("Incomplete telemetry map.");
                // Reopen occasionally in case the game restarted between two polls.
                reopenAt = now + 30_000;
            }

            var bytes = (int)Math.Min(view.Capacity, LiveBytes);
            frame.AsSpan(bytes).Clear();
            if (!ReadStableFrame(frame, () => view.ReadUInt64(24), buffer => view.ReadArray(0, buffer, 0, bytes)))
            {
                error = "ETS2 está actualizando sus datos. Se volverá a intentar.";
                return false;
            }
            if (frame[0] != 0) detectedRevision = BitConverter.ToUInt32(frame.AsSpan(40, 4));
            if (!hasPrevious || !frame.AsSpan().SequenceEqual(previous))
            {
                previousSnapshot = Parse(frame);
                (frame, previous) = (previous, frame);
                hasPrevious = true;
            }
            snapshot = previousSnapshot;
            if (snapshot is null) error = "ETS2 todavía no está enviando datos del viaje.";
            else snapshot = CoachTelemetry.Apply(snapshot, CoachTelemetry.Read());
            return snapshot is not null;
        }
        catch (FileNotFoundException)
        {
            Reset();
            error = "Esperando datos de ETS2.";
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            Reset();
            error = $"No se pudo leer ETS2: {ex.Message}";
            return false;
        }
    }

    public void Reset()
    {
        view?.Dispose();
        mapping?.Dispose();
        view = null;
        mapping = null;
        previousSnapshot = null;
        hasPrevious = false;
    }

    public void Dispose() => Reset();

    internal static byte[]? ReadStableFrame(Func<ulong> stamp, Action<byte[]> copy)
    {
        var buffer = new byte[MinimumBytes];
        return ReadStableFrame(buffer, stamp, copy) ? buffer : null;
    }

    private static bool ReadStableFrame(byte[] buffer, Func<ulong> stamp, Action<byte[]> copy)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var before = stamp();
            copy(buffer);
            var after = stamp();
            if (before == after && before == BitConverter.ToUInt64(buffer.AsSpan(24, 8))) return true;
        }
        return false;
    }

    // Offsets are from RenCloud's MIT-licensed scs-telemetry-common.hpp, tag V.1.12.1.
    // Rejecting a different revision avoids showing incorrect data if its layout changes.
    internal static TelemetrySnapshot? Parse(ReadOnlySpan<byte> data)
    {
        if (data.Length < MinimumBytes || data[0] == 0) return null;
        var revision = BitConverter.ToUInt32(data.Slice(40, 4));
        if (revision != ExpectedRevision)
            throw new InvalidDataException($"Versión de telemetría no compatible ({revision}); se necesita la 12.");
        var game = BitConverter.ToUInt32(data.Slice(52, 4));
        if (game != 1) return null; // 1 = ETS2, 2 = ATS
        var x = BitConverter.ToDouble(data.Slice(2200, 8));
        var z = BitConverter.ToDouble(data.Slice(2216, 8));
        var speed = BitConverter.ToSingle(data.Slice(948, 4));
        var odometer = BitConverter.ToSingle(data.Slice(1056, 4));
        if (!double.IsFinite(x) || !double.IsFinite(z) || !float.IsFinite(speed) || !float.IsFinite(odometer))
            return null;
        return new TelemetrySnapshot(
            Paused: data[4] != 0,
            OnJob: data[4300] != 0,
            Cargo: ReadString(data, 2620, 64),
            SourceCity: ReadString(data, 3004, 64),
            DestinationCity: ReadString(data, 2748, 64),
            X: x,
            Z: z,
            RouteDistanceMeters: FiniteFloat(data, 1060) ?? 0,
            PluginRevision: revision,
            RenderTime: BitConverter.ToUInt64(data.Slice(24, 8)),
            GameMinutes: BitConverter.ToUInt32(data.Slice(64, 4)),
            RouteSeconds: FiniteFloat(data, 1064) ?? 0,
            PlannedDistanceKm: BitConverter.ToUInt32(data.Slice(100, 4)),
            Signals: new TripSignals(
                Deadline: BitConverter.ToUInt32(data.Slice(88, 4)),
                FinishedAt: BitConverter.ToUInt32(data.Slice(448, 4)),
                Delivered: data[4303] != 0, Cancelled: data[4302] != 0,
                Loaded: data[1564] != 0, Ferry: data[4306] != 0, Refueling: data[4308] != 0,
                ParkBrake: data[1566] != 0,
                Speed: speed,
                Odometer: odometer,
                RestMinutes: BitConverter.ToInt32(data.Slice(500, 4)),
                DeliveredKm: FiniteFloat(data, 1460) ?? 0,
                JobKey: string.Join("|", ReadString(data, 2556, 64), ReadString(data, 2940, 64),
                    ReadString(data, 3068, 64), ReadString(data, 2684, 64), ReadString(data, 2812, 64)),
                DestinationId: ReadString(data, 2684, 64),
                Revenue: data[4303] != 0 ? BitConverter.ToInt64(data.Slice(4208, 8)) : null,
                DeliveredRevenue: BitConverter.ToInt64(data.Slice(4208, 8)),
                Train: data[4307] != 0, Fined: data[4304] != 0,
                FineAmount: BitConverter.ToInt64(data.Slice(4216, 8)),
                TruckWear: new[] { Fraction(data, 1036), Fraction(data, 1040), Fraction(data, 1044),
                    Fraction(data, 1048), Fraction(data, 1052) }.Max(),
                CargoDamage: Fraction(data, 1468), DeliveredCargoDamage: Fraction(data, 1456),
                OriginCompany: ReadString(data, 3132, 64), DestinationCompany: ReadString(data, 2876, 64),
                TrailerType: data.Length >= LiveBytes && data[6080] != 0 ? ReadString(data, 7048, 64) : null),
            Truck: new TruckInfo(ReadString(data, 2364, 64), ReadString(data, 2492, 64),
                FiniteFloat(data, 1000), FiniteFloat(data, 704), FiniteFloat(data, 1008), FiniteFloat(data, 1004)));
    }

    private static float? Fraction(ReadOnlySpan<byte> data, int offset) =>
        FiniteFloat(data, offset) is >= 0 and <= 1 and var value ? value : null;

    private static float? FiniteFloat(ReadOnlySpan<byte> data, int offset)
    {
        var value = BitConverter.ToSingle(data.Slice(offset, 4));
        return float.IsFinite(value) ? value : null;
    }

    private static string ReadString(ReadOnlySpan<byte> data, int offset, int length)
    {
        var slice = data.Slice(offset, length);
        var zero = slice.IndexOf((byte)0);
        return Encoding.UTF8.GetString(zero < 0 ? slice : slice[..zero]).Trim();
    }
}
