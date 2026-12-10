using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Ets2DiscordPresence;

internal sealed record TripEntry(Guid Id, string Key, string Origin, string Destination, string Cargo,
    DateTimeOffset Started, DateTimeOffset? Finished, string Result, double Km, double DrivingSeconds, string Notes = "", string Tags = "", bool Favorite = false, string? Truck = null, double FuelLitres = 0, string? Recording = null,
    DateTimeOffset? DeletedAt = null, bool? OnTime = null, double FuelKm = 0, int? Stops = null, TripMeasurements? Measurements = null, string? JourneyType = null, long? Revenue = null,
    string? JobIdentity = null, string? OriginCompany = null, string? DestinationCompany = null, string? TrailerType = null,
    uint? GameFinishedAt = null)
{
    public double? FuelLitresPer100Km => FuelKm >= 1 ? FuelLitres * 100 / FuelKm : null;
    public string FuelQuality => FuelLitresPer100Km is null ? "insufficient" :
        Measurements?.Quality == "complete" && FuelKm >= Measurements.ObservedKm * .8 ? "measured" : "partial";
}

internal sealed record TripMeasurements(string Quality, DateTimeOffset TrackedFrom, double ObservedKm = 0,
    double MovingSeconds = 0, double StoppedSeconds = 0, double SpeedSeconds = 0, double? MaximumKph = null,
    double RefueledLitres = 0, double? DeliveredKm = null, string[]? Countries = null, string? DestinationCountry = null,
    Dictionary<string, double>? CountryKm = null, DateTimeOffset? PickedUpAt = null,
    uint? PlannedKm = null, double RouteAdjustmentKm = 0, int Recalculations = 0,
    double FerryGameMinutes = 0, double TrainGameMinutes = 0, int Discontinuities = 0,
    FuelStop[]? Refuels = null, float? MaximumTruckWear = null, float? CargoDamage = null,
    TripFine[]? Fines = null, JourneyLeg[]? Legs = null, Dictionary<string, double>? TruckKm = null)
{
    public double? AverageKph => MovingSeconds > 0 ? SpeedSeconds / MovingSeconds : null;
}
internal sealed record FuelStop(DateTimeOffset Time, float BeforeLitres, float AfterLitres);
internal sealed record TripFine(DateTimeOffset Time, long Amount);
internal sealed record JourneyLeg(string Phase, DateTimeOffset Time);

internal sealed record JournalData(List<TripEntry> Entries, List<TripEntry> Pending, List<TripEntry>? Trash = null,
    HashSet<string>? DiscardedDeliveryKeys = null);

internal sealed class TripJournal
{
    public static string DataFolder => LocalData.Folder;
    private readonly string path;
    private readonly JournalData data;
    private readonly bool backgroundSaves;
    private readonly Action<string, JournalData> write;
    private Task<bool>? pendingSave;
    private bool saveRequested;

    internal long Revision { get; private set; }
    private TripEntry? active;
    private TelemetrySnapshot? previous;
    private long previousAt;
    private string? previousCountry;
    private long lastSaved;
    private bool dirty;
    private long? stoppedSince;
    private bool stopCounted;
    private float? fuelBeforeStop;
    private float? fuelAfterStop;

    internal sealed record ReadSnapshot(TripEntry[] Entries, TripEntry[] Trash);
    private ReadSnapshot? latestReadSnapshot;
    private long snapshotRevision = -1;

    internal ReadSnapshot ReadForQueries()
    {
        if (latestReadSnapshot is null || snapshotRevision != Revision)
        {
            latestReadSnapshot = new([.. data.Entries], [.. data.Trash!]);
            snapshotRevision = Revision;
        }
        return latestReadSnapshot;
    }

    public IReadOnlyList<TripEntry> Entries => data.Entries;
    public IReadOnlyList<TripEntry> Trash => data.Trash!;
    public string? Error { get; private set; }
    public bool Recovered { get; private set; }
    public DateTimeOffset? ActiveStarted => active?.Started;
    public DateTimeOffset? CoachStarted => drive?.JourneyType == "coach" ? drive.Started : null;
    public TripMeasurements? LiveMeasurements => active?.Measurements;

    public TripJournal(string? path = null, bool backgroundSaves = false, Action<string, JournalData>? write = null)
    {
        this.backgroundSaves = backgroundSaves;
        this.write = write ?? ((destination, snapshot) =>
            LocalData.WriteFile(destination, output => JsonSerializer.Serialize(output, snapshot)));
        this.path = path ?? Path.Combine(DataFolder, "trips.json");
        data = new([], [], [], []);
        try
        {
            if (File.Exists(this.path))
            {
                var saved = ReadData(this.path);
                data = saved with { Trash = saved.Trash ?? [], DiscardedDeliveryKeys = saved.DiscardedDeliveryKeys ?? [] };
                var expire = DateTimeOffset.UtcNow.AddDays(-30);
                foreach (var entry in data.Trash!.Where(entry => entry.DeletedAt < expire && entry.Result == "delivered"))
                    data.DiscardedDeliveryKeys!.Add(JourneyIdentity.DeliveryKey(entry));
                dirty = data.Trash!.RemoveAll(entry => entry.DeletedAt < expire) > 0;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            Error = "journal.read";
        }
    }

    internal static JournalData ReadData(string path, bool limitForImport = false)
    {
        using var file = File.OpenRead(path);
        if (limitForImport && file.Length > 50_000_000) throw new InvalidDataException("Journal exceeds the allowed size.");
        var saved = JsonSerializer.Deserialize<JournalData>(file);
        if (saved?.Entries is null || saved.Pending is null ||
            saved.Entries.Concat(saved.Pending).Concat(saved.Trash ?? []).Any(e => e is null || e.Id == Guid.Empty ||
                e.Key is null || e.Origin is null || e.Destination is null || e.Cargo is null ||
                e.Km is < 0 or > 1_000_000 || e.DrivingSeconds is < 0 or > 100_000_000))
            throw new InvalidDataException("Invalid journal.");
        return saved;
    }

    private TripEntry? drive;
    private TelemetrySnapshot? previousDrive;
    private long previousDriveAt;
    private long lastDrivingAt;

    public TripEntry? ObserveDrive(TelemetrySnapshot? trip, DateTimeOffset utc, long now, bool keepFreeDrive, bool gameRunning,
        bool collectLocations = true)
    {
        var kind = trip is { Coach: true, OnJob: true, DestinationCity.Length: > 0 } ? "coach"
            : trip is { OnJob: false } && keepFreeDrive ? "free" : null;
        var key = kind == "coach" ? JourneyIdentity.Current(trip) : kind;
        if (kind == "coach") key = JourneyIdentity.Hash(key!);
        TripEntry? closed = null;
        if (drive is { } activeDrive && (!gameRunning || trip is not null && key != activeDrive.Key
            || activeDrive.JourneyType == "free" && now - lastDrivingAt >= 300_000))
        {
            if (activeDrive.Km > 0 || activeDrive.DrivingSeconds > 0)
            {
                closed = activeDrive with { Finished = utc, Result = "ended" };
                data.Entries.Add(closed);
                MarkEntriesChanged();
            }
            data.Pending.RemoveAll(entry => entry.Id == activeDrive.Id);
            dirty = true;
            FlushAutomatic(now);
            drive = null;
            previousDrive = null;
        }

        if (trip is { Paused: false, Signals: { } current } && kind is not null)
        {
            if (drive is null && Math.Abs(current.Speed) > .25f)
            {
                drive = data.Pending.LastOrDefault(entry => entry.JourneyType == kind && entry.Key == key
                    && utc - entry.Started >= TimeSpan.Zero && utc - entry.Started < TimeSpan.FromHours(24))
                    ?? new TripEntry(Guid.NewGuid(), key!, collectLocations ? trip.SourceCity : "", collectLocations ? trip.DestinationCity : "", "",
                        utc, null, "", 0, 0, Truck: TruckLabel(trip.Truck), JourneyType: kind);
                SavePending(drive);
                lastDrivingAt = now;
            }
            if (trip.RenderTime != 0 && trip == previousDrive) return closed;
            if (drive is not null && previousDrive is { Signals: { } prior } previousTrip)
            {
                var delta = current.Odometer - prior.Odometer;
                var elapsed = now - previousDriveAt;
                if (ValidInterval(previousTrip, trip, delta, elapsed) && Math.Abs(current.Speed) > .25f)
                {
                    lastDrivingAt = now;
                    drive = drive with { Km = drive.Km + delta, DrivingSeconds = drive.DrivingSeconds + elapsed / 1000d,
                        Measurements = AccumulateTruck(drive.Measurements ?? new("partial", drive.Started), trip.Truck, delta) };
                    SavePending(drive);
                }
            }
            previousDrive = drive is null ? null : trip;
            previousDriveAt = now;
        }
        else previousDrive = null;
        if (now - lastSaved >= 15_000) FlushAutomatic(now);
        return closed;
    }

    public TripEntry? Observe(TelemetrySnapshot? trip, DateTimeOffset utc, long now, string? country = null,
        double? routeAdjustmentKm = null, bool collectLocations = true)
    {
        if (!collectLocations) country = null;
        if (trip?.Signals is not { } signals)
        {
            if (active?.Measurements is { } measurements)
            {
                var interrupted = FinishRefuel(measurements, utc);
                if (measurements.Quality == "complete") interrupted = interrupted with { Quality = "partial" };
                if (interrupted != measurements)
                {
                    active = active with { Measurements = interrupted };
                    SaveActive();
                }
            }
            previous = null;
            previousCountry = null;
            stoppedSince = null;
            stopCounted = false;
            fuelBeforeStop = fuelAfterStop = null;
            return null;
        }

        if (trip.RenderTime != 0 && trip == previous) return null;
        var old = previous?.Signals;
        var finished = active is not null && old is not null
            && signals.FinishedAt != 0 && (signals.FinishedAt != old.FinishedAt
                || signals.Delivered != old.Delivered || signals.Cancelled != old.Cancelled);
        TripEntry? summary = null;
        if (finished && active is { } ended)
        {
            var delivered = signals.Delivered != old!.Delivered;
            var cancelled = signals.Cancelled != old.Cancelled;
            if (delivered != cancelled)
            {
                var km = delivered && signals.DeliveredKm is > 0 and < 100_000 ? signals.DeliveredKm : ended.Km;
                summary = ended with
                {
                    Finished = utc, Result = delivered ? "delivered" : "cancelled", Km = km,
                    Revenue = delivered ? signals.DeliveredRevenue ?? signals.Revenue : null, GameFinishedAt = signals.FinishedAt,
                    Measurements = ended.Measurements is { } measured ? AddLeg(measured, delivered ? "delivered" : "cancelled", utc) with
                    {
                        DeliveredKm = delivered && signals.DeliveredKm is > 0 and < 100_000 ? signals.DeliveredKm : null,
                        DestinationCountry = delivered ? country : null,
                        CargoDamage = delivered ? signals.DeliveredCargoDamage ?? measured.CargoDamage : measured.CargoDamage
                    } : null,
                    OnTime = delivered && old.Deadline > 0 ? signals.FinishedAt <= old.Deadline : null
                };
                if (delivered && (data.DiscardedDeliveryKeys!.Contains(JourneyIdentity.DeliveryKey(ended))
                    || data.Entries.Concat(data.Trash!).Any(entry => entry.Result == "delivered" && JourneyIdentity.SameDelivery(entry, ended))))
                    summary = null;
                if (summary is not null) data.Entries.Add(summary);
                data.Pending.RemoveAll(item => item.Id == ended.Id);
                active = null;
                MarkEntriesChanged();
                FlushAutomatic(now);
            }
        }

        var transport = JourneyIdentity.Transport(old, signals);

        if (trip.OnJob && signals.Deadline > 0 && !string.IsNullOrWhiteSpace(trip.DestinationCity))
        {
            var key = $"{signals.Deadline}|{signals.JobKey}|{trip.SourceCity}|{trip.DestinationCity}|{trip.Cargo}";
            var identity = JourneyIdentity.Freight(trip);
            if (identity is not null) identity = JourneyIdentity.Hash(identity);
            var sameTrip = active is not null && (identity is not null && active.JobIdentity == identity || active.Key == key);
            if (!sameTrip)
            {
                stoppedSince = null;
                stopCounted = false;
                fuelBeforeStop = fuelAfterStop = null;
                active = data.Pending.LastOrDefault(item => item.JourneyType is null && (item.JobIdentity == identity && identity is not null
                    || item.JobIdentity is null && (item.Key == key || JourneyIdentity.DeliveryKey(item) == identity)));
                Recovered = active is not null;
                active ??= new TripEntry(Guid.NewGuid(), collectLocations ? key : identity ?? JourneyIdentity.Hash(key),
                    collectLocations ? trip.SourceCity : "", collectLocations ? trip.DestinationCity : "", trip.Cargo,
                    utc, null, "", 0, 0, Truck: TruckLabel(trip.Truck), Stops: 0);
                var quality = Recovered ? "recovered" : previous is { OnJob: false } ? "complete" : "partial";
                var measurements = active.Measurements ?? new TripMeasurements(quality, utc,
                    PlannedKm: trip.PlannedDistanceKm > 0 ? trip.PlannedDistanceKm : null, Legs: [new("accepted", utc)]);
                if (!collectLocations)
                {
                    active = active with { Origin = "", Destination = "", Key = identity ?? JourneyIdentity.Hash(key) };
                    measurements = measurements with { Countries = null, DestinationCountry = null, CountryKm = null };
                }
                active = active with { JobIdentity = identity,
                    OriginCompany = collectLocations ? Nonempty(signals.OriginCompany) : null,
                    DestinationCompany = collectLocations ? Nonempty(signals.DestinationCompany) : null,
                    TrailerType = Nonempty(signals.TrailerType), Measurements = measurements with { Quality = quality } };
                SaveActive();
                FlushAutomatic(now);
            }
            if (active is { TrailerType: null } && Nonempty(signals.TrailerType) is { } trailer)
            {
                active = active with { TrailerType = trailer };
                SaveActive();
            }
            if (signals.Loaded && !trip.Paused && active?.Measurements is { PickedUpAt: null } pickup)
            {
                active = active with { Measurements = AddLeg(pickup with { PickedUpAt = utc }, "pickup", utc) };
                SaveActive();
            }
            if (signals.Loaded && !trip.Paused && country is not null && active?.Measurements is { } observed
                && observed.Countries?.LastOrDefault() != country)
            {
                active = active with { Measurements = observed with { Countries = [.. observed.Countries ?? [], country] } };
                SaveActive();
            }
            if (sameTrip && old is not null && previous is { OnJob: true } && active?.Measurements is { } events)
            {
                var distanceDelta = signals.Odometer - old.Odometer;
                var changed = previous.RenderTime != trip.RenderTime || trip.RenderTime == 0;
                var compatible = !previous.Paused && !trip.Paused && ValidInterval(previous, trip, distanceDelta, now - previousAt);
                var gameDelta = (long)trip.GameMinutes - previous.GameMinutes;
                if (transport is not null && gameDelta is > 0 and <= 1440)
                    events = AddLeg(events with
                    {
                        FerryGameMinutes = events.FerryGameMinutes + (transport == "ferry" ? gameDelta : 0),
                        TrainGameMinutes = events.TrainGameMinutes + (transport == "train" ? gameDelta : 0)
                    }, transport, utc);
                if (changed && (gameDelta < 0 || distanceDelta is < 0 or > .6f
                    || Math.Abs(trip.X - previous.X) + Math.Abs(trip.Z - previous.Z) > 1500) && transport is null)
                    events = events with { Discontinuities = events.Discontinuities + 1 };
                if (routeAdjustmentKm is { } adjustment && Math.Abs(adjustment) <= 10_000 && gameDelta >= 0)
                    events = AddLeg(events with
                    {
                        RouteAdjustmentKm = events.RouteAdjustmentKm + adjustment,
                        Recalculations = events.Recalculations + 1
                    }, "route_changed", utc);
                if (changed && signals.Fined != old.Fined && signals.FineAmount is { } fine &&
                    fine is >= -1_000_000 and <= 1_000_000 && events.Fines is not { Length: >= 1024 })
                    events = events with { Fines = [.. events.Fines ?? [], new(utc, Math.Abs(fine))] };
                if (compatible && previous.Truck?.FuelPercent is not null && trip.Truck?.FuelPercent is not null)
                    events = ObserveRefuel(events, old, signals, previous.Truck.Litres!.Value, trip.Truck.Litres!.Value, utc);
                else if (changed) events = FinishRefuel(events, utc);
                if (events != active.Measurements)
                {
                    active = active with { Measurements = events };
                    SaveActive();
                }
            }
            if (sameTrip && old is { Loaded: true } && signals.Loaded && previous is { Paused: false, OnJob: true } && !trip.Paused)
            {
                var delta = signals.Odometer - old.Odometer;
                var elapsed = now - previousAt;
                var valid = ValidInterval(previous, trip, delta, elapsed);
                if (valid && Math.Abs(signals.Speed) <= .25f)
                {
                    stoppedSince ??= now;
                    if (!stopCounted && now - stoppedSince >= 10_000)
                    {
                        stopCounted = true;
                        active = active! with { Stops = (active.Stops ?? 0) + 1 };
                        SaveActive();
                    }
                }
                else
                {
                    stoppedSince = null;
                    stopCounted = false;
                }
                if (active?.Measurements is { } measured && valid)
                {
                    var seconds = elapsed / 1000d;
                    var speed = Math.Abs(signals.Speed) * 3.6;
                    var moving = Math.Abs(signals.Speed) > .25f;
                    var litres = previous.Truck?.FuelPercent is not null && trip.Truck?.FuelPercent is not null
                        ? previous.Truck.Litres - trip.Truck.Litres : null;
                    var used = litres is >= 0 and <= 2 && !old.Refueling && !signals.Refueling;
                    measured = AddLeg(measured, moving ? "driving" : "stopped", utc);
                    var countryKm = measured.CountryKm;
                    if (delta > 0 && country is not null && country == previousCountry)
                    {
                        countryKm = countryKm is null ? new() : new(countryKm);
                        countryKm[country] = countryKm.GetValueOrDefault(country) + delta;
                    }
                    active = active with
                    {
                        Km = active.Km + delta,
                        DrivingSeconds = active.DrivingSeconds + (moving ? seconds : 0),
                        FuelLitres = active.FuelLitres + (used ? litres!.Value : 0),
                        FuelKm = active.FuelKm + (used ? delta : 0),
                        Measurements = AccumulateTruck(measured, trip.Truck, delta) with
                        {
                            ObservedKm = measured.ObservedKm + delta,
                            MovingSeconds = measured.MovingSeconds + (moving ? seconds : 0),
                            StoppedSeconds = measured.StoppedSeconds + (moving ? 0 : seconds),
                            SpeedSeconds = measured.SpeedSeconds + (moving ? speed * seconds : 0),
                            MaximumKph = Math.Max(measured.MaximumKph ?? 0, speed),
                            MaximumTruckWear = Maximum(measured.MaximumTruckWear, signals.TruckWear),
                            CargoDamage = signals.CargoDamage ?? measured.CargoDamage,
                            CountryKm = countryKm
                        }
                    };
                    SaveActive();
                }
            }
        }
        else if (!trip.OnJob)
        {
            active = null;
            Recovered = false;
        }

        if (trip.Paused || !trip.OnJob)
        {
            stoppedSince = null;
            stopCounted = false;
        }
        previous = trip;
        previousCountry = country;
        previousAt = now;
        if (now - lastSaved >= 15_000) FlushAutomatic(now);
        return summary;
    }

    internal static bool ValidInterval(TelemetrySnapshot previous, TelemetrySnapshot current, double delta, long elapsed) =>
        elapsed is > 0 and <= 6000 && delta is >= 0 and <= .6
        && previous.Signals is { Speed: >= -100 and <= 100 }
        && current.Signals is { Speed: >= -100 and <= 100 }
        && JourneyIdentity.Transport(previous.Signals, current.Signals) is null
        && SameTruck(previous.Truck, current.Truck)
        && current.GameMinutes >= previous.GameMinutes
        && (previous.RenderTime != current.RenderTime || current.RenderTime == 0)
        && double.IsFinite(current.X) && double.IsFinite(current.Z)
        && Math.Abs(current.X - previous.X) + Math.Abs(current.Z - previous.Z) <= 1500;

    public bool UpdateDetails(Guid id, string notes, string tags, bool favorite)
    {
        var index = data.Entries.FindIndex(entry => entry.Id == id);
        if (index < 0) return false;
        var previous = data.Entries[index];
        data.Entries[index] = previous with { Notes = notes, Tags = tags, Favorite = favorite };
        MarkEntriesChanged();
        Flush();
        if (Error is null) return true;
        data.Entries[index] = previous;
        return false;
    }

    public bool Remove(Guid id)
    {
        var index = data.Entries.FindIndex(entry => entry.Id == id);
        if (index < 0) return false;
        var previous = data.Entries[index];
        data.Entries.RemoveAt(index);
        data.Trash!.Add(previous with { DeletedAt = DateTimeOffset.UtcNow });
        MarkEntriesChanged();
        Flush();
        if (Error is null) return true;
        data.Trash.RemoveAt(data.Trash.Count - 1);
        data.Entries.Insert(index, previous);
        return false;
    }

    public bool Restore(Guid id)
    {
        var entry = data.Trash!.Find(item => item.Id == id);
        if (entry is null || data.Entries.Any(item => item.Id == id)) return false;
        data.Trash.Remove(entry);
        data.Entries.Add(entry with { DeletedAt = null });
        MarkEntriesChanged();
        Flush();
        if (Error is null) return true;
        data.Entries.RemoveAt(data.Entries.Count - 1);
        data.Trash.Add(entry);
        return false;
    }

    public (int Added, int Merged) Import(IEnumerable<TripEntry> imported)
    {
        if (Error == "journal.read") throw new InvalidDataException("The existing journal could not be read.");
        var previous = data.Entries.ToArray();
        var byId = new Dictionary<Guid, int>();
        var byJob = new Dictionary<string, int>(StringComparer.Ordinal);
        var byLegacyKey = new Dictionary<string, int>(StringComparer.Ordinal);
        var deletedIds = data.Trash!.Select(entry => entry.Id).ToHashSet();
        var deletedJobs = data.Trash!.Where(entry => entry.Result == "delivered")
            .Select(JourneyIdentity.DeliveryKey).ToHashSet(StringComparer.Ordinal);
        deletedJobs.UnionWith(data.DiscardedDeliveryKeys!);
        for (var i = 0; i < data.Entries.Count; i++) Index(data.Entries[i], i);

        var added = 0;
        var merged = 0;
        foreach (var entry in imported)
        {
            if (entry.Finished is null || entry.DeletedAt is not null || deletedIds.Contains(entry.Id)
                || entry.Result == "delivered" && deletedJobs.Contains(JourneyIdentity.DeliveryKey(entry))) continue;
            if (byId.TryGetValue(entry.Id, out var index) || entry.Result == "delivered" &&
                (byJob.TryGetValue(JourneyIdentity.DeliveryKey(entry), out index) || byLegacyKey.TryGetValue(entry.Key, out index)
                    && JourneyIdentity.SameDelivery(entry, data.Entries[index])))
            {
                var old = data.Entries[index];
                var notes = string.IsNullOrWhiteSpace(entry.Notes) || old.Notes == entry.Notes ||
                    $"\n\n{old.Notes}\n\n".Contains($"\n\n{entry.Notes}\n\n", StringComparison.Ordinal)
                    ? old.Notes ?? "" : string.Join("\n\n", new[] { old.Notes, entry.Notes }.Where(note => !string.IsNullOrWhiteSpace(note)));
                var tags = string.Join(", ", JournalQuery.Tags(old.Tags).Concat(JournalQuery.Tags(entry.Tags))
                    .Distinct(StringComparer.OrdinalIgnoreCase));
                var updated = old with { Notes = notes, Tags = tags, Favorite = old.Favorite || entry.Favorite,
                    Recording = old.Recording ?? entry.Recording, Measurements = old.Measurements ?? entry.Measurements };
                if (updated == old) continue;
                data.Entries[index] = updated;
                merged++;
                continue;
            }
            Index(entry, data.Entries.Count);
            data.Entries.Add(entry);
            added++;
        }

        if (added + merged == 0) return (0, 0);
        MarkEntriesChanged();
        Flush();
        if (Error is null) return (added, merged);

        data.Entries.Clear();
        data.Entries.AddRange(previous);
        MarkEntriesChanged();
        throw new IOException("Could not save imported journeys.");

        void Index(TripEntry entry, int index)
        {
            byId.TryAdd(entry.Id, index);
            if (entry.Result != "delivered") return;
            byJob.TryAdd(JourneyIdentity.DeliveryKey(entry), index);
            byLegacyKey.TryAdd(entry.Key, index);
        }

    }

    public void AttachRecording(Guid id, string recording)
    {
        var index = data.Entries.FindIndex(entry => entry.Id == id);
        if (index < 0) return;
        data.Entries[index] = data.Entries[index] with { Recording = recording };
        MarkEntriesChanged();
        FlushAutomatic(Environment.TickCount64);
    }

    public bool EditMany(IEnumerable<Guid> ids, string? tag, bool favorite)
    {
        var selected = ids.ToHashSet();
        var previous = data.Entries.ToArray();
        for (var index = 0; index < data.Entries.Count; index++)
        {
            var entry = data.Entries[index];
            if (!selected.Contains(entry.Id)) continue;
            var tags = tag is null ? entry.Tags : string.Join(", ", JournalQuery.Tags(entry.Tags).Append(tag)
                .Distinct(StringComparer.CurrentCultureIgnoreCase));
            data.Entries[index] = entry with { Tags = tags, Favorite = favorite || entry.Favorite };
        }
        MarkEntriesChanged();
        Flush();
        if (Error is null) return true;
        data.Entries.Clear();
        data.Entries.AddRange(previous);
        return false;
    }

    public bool Move(Guid id, TripJournal target) => MoveMany([id], target);

    public bool MoveMany(IEnumerable<Guid> ids, TripJournal target)
    {
        if (target.Error is not null || Error is not null || string.Equals(path, target.path, StringComparison.OrdinalIgnoreCase)) return false;
        var selected = ids.ToHashSet();
        var before = data.Entries.ToArray();
        var entries = before.Where(entry => selected.Contains(entry.Id)).ToArray();
        if (entries.Length == 0) return false;
        var existing = target.data.Entries.Select(entry => entry.Id).ToHashSet();
        var added = entries.Where(entry => existing.Add(entry.Id)).ToArray();
        if (added.Length > 0)
        {
            target.data.Entries.AddRange(added);
            target.MarkEntriesChanged();
            target.Flush();
            if (target.Error is not null)
            {
                target.data.Entries.RemoveAll(added.Contains);
                return false;
            }
        }
        data.Entries.RemoveAll(entry => selected.Contains(entry.Id));
        MarkEntriesChanged();
        Flush();
        if (Error is null) return true;
        data.Entries.Clear();
        data.Entries.AddRange(before);
        if (added.Length > 0)
        {
            target.data.Entries.RemoveAll(added.Contains);
            target.MarkEntriesChanged();
            target.Flush();
        }
        return false;
    }

    private TripMeasurements ObserveRefuel(TripMeasurements measurements, TripSignals old, TripSignals signals,
        float before, float after, DateTimeOffset utc)
    {
        if ((old.Refueling || signals.Refueling) && Math.Abs(signals.Speed) <= .25f && after > before)
        {
            fuelBeforeStop ??= before;
            fuelAfterStop = after;
            measurements = measurements with { RefueledLitres = measurements.RefueledLitres + after - before };
        }
        return signals.Refueling ? measurements : FinishRefuel(measurements, utc);
    }

    private TripMeasurements FinishRefuel(TripMeasurements measurements, DateTimeOffset utc)
    {
        if (fuelBeforeStop is not { } first || fuelAfterStop is not { } last) return measurements;
        fuelBeforeStop = fuelAfterStop = null;
        if (measurements.Refuels is { Length: >= 1024 }) return measurements;
        return AddLeg(measurements with { Refuels = [.. measurements.Refuels ?? [], new(utc, first, last)] }, "fuel", utc);
    }

    private static TripMeasurements AccumulateTruck(TripMeasurements measurement, TruckInfo? truck, double km)
    {
        if (km <= 0 || TruckLabel(truck) is not { } label) return measurement;
        var trucks = measurement.TruckKm is { } existing ? new Dictionary<string, double>(existing) : new();
        if (trucks.Count >= 128 && !trucks.ContainsKey(label)) return measurement;
        trucks[label] = trucks.GetValueOrDefault(label) + km;
        return measurement with { TruckKm = trucks };
    }

    private static bool SameTruck(TruckInfo? left, TruckInfo? right) =>
        left?.Brand == right?.Brand && left?.Model == right?.Model && left?.Capacity == right?.Capacity;

    private static float? Maximum(float? left, float? right) =>
        left is { } a && right is { } b ? Math.Max(a, b) : left ?? right;

    private static string? Nonempty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static TripMeasurements AddLeg(TripMeasurements measurement, string phase, DateTimeOffset utc)
    {
        if (measurement.Legs is { Length: > 0 } legs && (legs[^1].Phase == phase || legs.Length >= 2048))
            return measurement;
        return measurement with { Legs = [.. measurement.Legs ?? [], new(phase, utc)] };
    }

    private static string? TruckLabel(TruckInfo? truck)
    {
        if (truck is null) return null;
        var label = $"{truck.Brand} {truck.Model}".Trim();
        return label.Length == 0 ? null : label;
    }

    private void MarkEntriesChanged()
    {
        dirty = true;
        Revision++;
    }

    private bool WriteSnapshot(JournalData snapshot)
    {
        using var measurement = EngineMetrics.Measure(EngineMetrics.JournalWriteTime);
        try
        {
            write(path, snapshot);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            EngineMetrics.JournalWriteErrors.Add(1);
            return false;
        }
    }

    private void FinishPendingSave()
    {
        if (pendingSave is not { IsCompleted: true } completed) return;
        pendingSave = null;
        var saved = completed.GetAwaiter().GetResult();
        Error = saved ? null : "journal.write";
        if (!saved) dirty = true;
    }

    public void PollSave(long now)
    {
        FinishPendingSave();
        if (saveRequested && pendingSave is null) FlushAutomatic(now);
    }

    private void FlushAutomatic(long now)
    {
        if (!backgroundSaves) { Flush(now); return; }
        lastSaved = now;
        FinishPendingSave();
        if (Error == "journal.read" || !dirty) { saveRequested = false; return; }
        if (pendingSave is not null)
        {
            saveRequested = true;
            return;
        }

        // Trip entries are immutable records. Copy the lists on their owning thread.
        var snapshot = new JournalData([.. data.Entries], [.. data.Pending], [.. data.Trash!], [.. data.DiscardedDeliveryKeys!]);
        dirty = false;
        saveRequested = false;
        pendingSave = Task.Run(() => WriteSnapshot(snapshot));
    }

    public void Flush(long now = 0)
    {
        lastSaved = now;
        saveRequested = false;
        if (pendingSave is { IsCompleted: false } save && !save.Wait(TimeSpan.FromSeconds(5)))
        {
            Error = "journal.write";
            return;
        }
        FinishPendingSave();
        if (!dirty || Error == "journal.read") return;
        var saved = WriteSnapshot(data);
        dirty = !saved;
        Error = saved ? null : "journal.write";
    }

    private void SaveActive()
    {
        SavePending(active!);
    }

    private void SavePending(TripEntry trip)
    {
        data.Pending.RemoveAll(item => item.Id == trip.Id);
        data.Pending.Add(trip);
        if (data.Pending.Count > 32) data.Pending.RemoveAt(0);
        dirty = true;
    }

    public static void Export(string file, IEnumerable<TripEntry> entries, bool english)
    {
        using var csv = new StreamWriter(file, append: false, new UTF8Encoding(true)) { NewLine = "\r\n" };
        csv.Write(english
            ? "Finished,Origin,Destination,Cargo,Result,Distance km,Driving minutes,Trip type,Revenue\r\n"
            : "Fecha,Origen,Destino,Carga,Resultado,Distancia km,Minutos al volante,Tipo de viaje,Ingresos\r\n");
        foreach (var entry in entries)
        {
            var result = entry.Result switch
            {
                "delivered" => english ? "Delivered" : "Entregada",
                "ended" => english ? "Session ended" : "Sesión cerrada",
                _ => english ? "Cancelled" : "Cancelada"
            };
            var kind = entry.JourneyType switch
            {
                "coach" => english ? "Passengers" : "Pasajeros",
                "free" => english ? "Free driving" : "Conducción libre",
                _ => english ? "Delivery" : "Entrega"
            };
            csv.WriteLine(string.Join(',', Csv(entry.Finished?.ToLocalTime().ToString("O") ?? ""),
                Csv(entry.Origin), Csv(entry.Destination), Csv(entry.Cargo), Csv(result),
                entry.Km.ToString("0.0", CultureInfo.InvariantCulture),
                (entry.DrivingSeconds / 60).ToString("0.0", CultureInfo.InvariantCulture), Csv(kind),
                entry.Revenue?.ToString(CultureInfo.InvariantCulture) ?? ""));
        }
    }

    private static string Csv(string value)
    {
        if (value.TrimStart().StartsWith('=') || value.TrimStart().StartsWith('+') ||
            value.TrimStart().StartsWith('-') || value.TrimStart().StartsWith('@') ||
            value.StartsWith('\t') || value.StartsWith('\r') || value.StartsWith('\n'))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
