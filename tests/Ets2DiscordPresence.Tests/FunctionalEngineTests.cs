using System.Buffers.Binary;
using System.IO.Pipes;
using System.Text.Json;
using Xunit;

namespace Ets2DiscordPresence.Tests;

public sealed class FunctionalEngineTests
{
    private static readonly DateTimeOffset Origin = new(2026, 1, 3, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RestoresJobStartAndDeduplicatesARepeatedDeliveryAfterLoadingAnOldSave()
    {
        using var folder = new Scratch();
        var file = folder.File("trips.json");
        var before = Freight(1);
        var journal = new TripJournal(file);
        journal.Observe(before, Origin, 0, "FR");
        journal.Observe(Freight(2, 500.1f), Origin.AddSeconds(2), 2000, "FR");
        journal.Flush();

        journal = new TripJournal(file);
        var localized = Freight(3, 499.8f) with { Cargo = "Maquinaria", SourceCity = "París" };
        journal.Observe(localized, Origin.AddMinutes(2), 10000, "FR");
        Assert.Equal(Origin, journal.ActiveStarted);
        Assert.True(journal.Recovered);

        var delivered = Complete(localized, 4, 750, raised: false);
        // The RenCloud delivered bit changes in either direction.
        localized = localized with { Signals = localized.Signals! with { Delivered = true }, RenderTime = 4 };
        journal.Observe(localized, Origin.AddMinutes(2).AddSeconds(1), 11000);
        var entry = Assert.IsType<TripEntry>(journal.Observe(delivered with { RenderTime = 5 }, Origin.AddMinutes(3), 15000, "DE"));
        Assert.Equal(45000, entry.Revenue);
        Assert.True(entry.OnTime);
        Assert.Equal(750u, entry.GameFinishedAt);
        Assert.Equal(3, entry.DrivingSeconds);
        Assert.Equal("DE", entry.Measurements?.DestinationCountry);

        journal = new TripJournal(file);
        journal.Observe(before, Origin.AddHours(1), 1);
        Assert.Null(journal.Observe(Complete(before, 2, 751), Origin.AddHours(1).AddMinutes(1), 2000));
        Assert.Single(journal.Entries);
    }

    [Fact]
    public void RecordsFuelTransportRouteDamageAndFinesWithoutCountingTheTeleport()
    {
        using var folder = new Scratch();
        var journal = new TripJournal(folder.File("trips.json"));
        var first = Freight(1);
        var moving = Freight(2, 500.1f);
        var atPump = moving with { RenderTime = 3, Truck = moving.Truck! with { Litres = 100 },
            Signals = moving.Signals! with { Speed = 0, Refueling = true } };
        var filled = atPump with { RenderTime = 4, Truck = atPump.Truck! with { Litres = 155 } };
        var ferry = filled with { RenderTime = 5, GameMinutes = 180, X = 40_000,
            Signals = filled.Signals! with { Ferry = true, Refueling = false, Odometer = 800 } };
        var after = ferry with { RenderTime = 6, X = 40_010, GameMinutes = 181,
            Signals = ferry.Signals! with { Odometer = 800.1f, Speed = 16, Fined = true, FineAmount = -140,
                TruckWear = .2f, CargoDamage = .04f } };
        journal.Observe(first, Origin, 0, "FR");
        journal.Observe(moving, Origin.AddSeconds(2), 2000, "FR", 12.5);
        journal.Observe(atPump, Origin.AddSeconds(4), 4000, "FR");
        journal.Observe(filled, Origin.AddSeconds(6), 6000, "FR");
        journal.Observe(ferry, Origin.AddSeconds(8), 8000, "GB");
        journal.Observe(after, Origin.AddSeconds(10), 10000, "GB");
        var delivered = journal.Observe(Complete(after, 7, 901), Origin.AddSeconds(12), 12000, "GB");

        var values = Assert.IsType<TripMeasurements>(delivered?.Measurements);
        Assert.Equal(180, values.FerryGameMinutes);
        Assert.Equal(0, values.TrainGameMinutes);
        Assert.InRange(values.ObservedKm, .19, .21);
        Assert.Equal(12.5, values.RouteAdjustmentKm);
        Assert.Equal(1, values.Recalculations);
        Assert.Equal(.2f, values.MaximumTruckWear);
        Assert.Equal(.04f, values.CargoDamage);
        Assert.Equal(140, Assert.Single(values.Fines!).Amount);
        var refuel = Assert.Single(values.Refuels!);
        Assert.Equal(100, refuel.BeforeLitres);
        Assert.Equal(155, refuel.AfterLitres);
        Assert.False(delivered!.OnTime);
        Assert.Equal("insufficient", delivered.FuelQuality);
        Assert.Contains(values.Legs!, leg => leg.Phase == "ferry");
        Assert.Null(delivered.FuelLitresPer100Km);
    }

    [Fact]
    public void FreeDriveClosesOnAcceptanceAndKeepsDistanceByTruck()
    {
        using var folder = new Scratch();
        var journal = new TripJournal(folder.File("trips.json"));
        var a = Freight(1) with { OnJob = false };
        var b = Freight(2, 500.2f) with { OnJob = false };
        var c = Freight(3, 120) with { OnJob = false, Truck = new("Scania", "S", 500, 800) };
        var d = c with { RenderTime = 4, Signals = c.Signals! with { Odometer = 120.2f } };
        journal.ObserveDrive(a, Origin, 0, true, true);
        journal.ObserveDrive(b, Origin.AddSeconds(2), 2000, true, true);
        journal.ObserveDrive(c, Origin.AddSeconds(4), 4000, true, true);
        journal.ObserveDrive(d, Origin.AddSeconds(6), 6000, true, true);
        var ended = journal.ObserveDrive(Freight(5), Origin.AddSeconds(8), 8000, true, true);

        Assert.Equal("free", ended?.JourneyType);
        Assert.Equal(4, ended?.DrivingSeconds);
        Assert.InRange(ended!.Km, .39, .41);
        Assert.Equal(2, ended.Measurements?.TruckKm?.Count);
        Assert.Single(new TripJournal(folder.File("trips.json")).Entries);
    }

    [Fact]
    public void OmittedJournalLocationsStayOutOfTheFileAndDedupStillWorks()
    {
        using var folder = new Scratch();
        var file = folder.File("trips.json");
        var journal = new TripJournal(file);
        var sample = Freight(1) with { Signals = Freight(1).Signals! with { OriginCompany = "Maison Secret" } };
        journal.Observe(sample, Origin, 0, "FR", collectLocations: false);
        var delivered = journal.Observe(Complete(sample, 2, 750), Origin.AddSeconds(2), 2000, "DE", collectLocations: false);
        Assert.Equal("", delivered?.Origin);
        Assert.Null(delivered?.Measurements?.Countries);
        var serialized = File.ReadAllText(file);
        Assert.DoesNotContain("Paris", serialized);
        Assert.DoesNotContain("Berlin", serialized);
        Assert.DoesNotContain("Maison Secret", serialized);
        Assert.DoesNotContain("paris", serialized);
        var normal = new TripJournal(file);
        normal.Observe(sample, Origin, 0);
        Assert.Null(normal.Observe(Complete(sample, 2, 751), Origin.AddHours(1), 2000));
    }

    [Fact]
    public void ImportDeduplicatesByJobAndMergesNotesAndTagsOnlyOnce()
    {
        using var folder = new Scratch();
        var journal = new TripJournal(folder.File("trips.json"));
        var first = Entry() with { Notes = "Original", Tags = "a" };
        var other = first with { Id = Guid.NewGuid(), Notes = "Imported", Tags = "b", Favorite = true };
        Assert.Equal((1, 0), journal.Import([first]));
        Assert.Equal((0, 1), journal.Import([other]));
        Assert.Equal((0, 0), journal.Import([other]));
        var merged = Assert.Single(journal.Entries);
        Assert.Equal("Original\n\nImported", merged.Notes);
        Assert.Equal("a, b", merged.Tags);
        Assert.True(merged.Favorite);
    }

    [Fact]
    public void ReportsEquivalentDateRangesAndUsesMeasuredTruckDistances()
    {
        var entry = Entry() with { Truck = "Old", Revenue = 100, Km = 25, DestinationCompany = "Acme",
            Measurements = new TripMeasurements("complete", Origin, Countries: ["FR", "DE"], DestinationCountry: "DE",
                TruckKm: new() { ["Volvo FH"] = 12, ["Scania S"] = 13 }) };
        var date = DateOnly.FromDateTime(Origin.LocalDateTime);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(JournalStatistics.Compare(
            [entry, entry with { Id = Guid.NewGuid(), Finished = Origin.AddDays(-2), Revenue = 250 }], date.AddDays(-1), date)));
        var now = doc.RootElement.GetProperty("Current");
        var previous = doc.RootElement.GetProperty("Previous");
        Assert.Equal(1, now.GetProperty("Delivered").GetInt32());
        Assert.Equal(1, previous.GetProperty("Delivered").GetInt32());
        Assert.Equal(4, now.GetProperty("RevenueByRoute")[0].GetProperty("PerKm").GetDouble());
        Assert.Equal("FR", now.GetProperty("CountriesPassed")[0].GetString());
        Assert.Equal("Acme", now.GetProperty("DeliveredByCompany")[0].GetProperty("Company").GetString());
        Assert.Equal(13, now.GetProperty("KilometresByTruck").GetProperty("Scania S").GetDouble());
    }

    [Fact]
    public void BufferTrimsItsWindowAndNormalizesTimestamps()
    {
        var buffer = new RollingRecording();
        buffer.Observe(Freight(1), 1000, 3, null);
        buffer.Observe(Freight(2), 2000, 3, "fuel");
        buffer.Observe(Freight(3), 4000, 3, null);
        buffer.Observe(Freight(4), 5000, 3, null);
        var clip = buffer.Slice(5000, 3);
        Assert.NotNull(clip);
        Assert.Equal(2000, clip.Value.Start);
        Assert.Equal(new long[] { 0, 2000, 3000 }, clip.Value.Frames.Select(frame => frame.ElapsedMs));
        Assert.Equal("fuel", clip.Value.Frames[0].Event);
        buffer.Clear();
        Assert.Null(buffer.Slice(5000, 3));
    }

    [Fact]
    public void AnonymizedRecordingKeepsTimelineButDropsNamesLocationsAndPrivateMarkers()
    {
        var trip = Freight(1) with { X = 12.345, Z = 67, Signals = Freight(1).Signals! with { OriginCompany = "Private depot" } };
        var frames = RecordingExport.WithoutPersonalData([
            new(0, trip, "My marker", "border:FR", "Personal note"),
            new(2000, trip, Event: "fuel")
        ]).ToArray();
        var serialized = JsonSerializer.Serialize(frames);
        foreach (var secret in new[] { "Paris", "Berlin", "border:FR", "Private depot", "My marker", "Personal note", "12.345" })
            Assert.DoesNotContain(secret, serialized);
        Assert.Equal(2000, frames[1].ElapsedMs);
        Assert.Equal("fuel", frames[1].Event);
        Assert.Equal(trip.Signals!.Speed, frames[1].Trip?.Signals?.Speed);
    }

    [Fact]
    public void GeoJsonUsesLongitudeFirstAndBreaksAcrossTeleports()
    {
        using var folder = new Scratch();
        var file = folder.File("route.geojson");
        var trip = Freight(1) with { X = 16660, Z = 4150 };
        RecordingExport.GeoJson(file, [new(0, trip), new(1000, trip with { X = 16700 }),
            new(2000, trip with { X = 40000 }), new(3000, trip with { X = 40040 })]);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(file));
        var geometry = doc.RootElement.GetProperty("features")[0].GetProperty("geometry");
        var coords = geometry.GetProperty("coordinates");
        Assert.Equal("MultiLineString", geometry.GetProperty("type").GetString());
        Assert.Equal(2, coords.GetArrayLength());
        Assert.Equal(15, coords[0][0][0].GetDouble(), 8);
        Assert.Equal(50, coords[0][0][1].GetDouble(), 8);
    }

    [Fact]
    public void SteamFindsASecondaryLibraryWithSpacesAndARegisteredInstallDirectory()
    {
        using var scratch = new Scratch();
        var steam = scratch.File("Steam");
        var library = scratch.File("Biblioteca de juegos");
        var game = Path.Combine(library, "steamapps", "common", "ETS2 prueba");
        Directory.CreateDirectory(Path.Combine(game, "bin", "win_x64"));
        File.WriteAllText(Path.Combine(game, "bin", "win_x64", "eurotrucks2.exe"), "");
        Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
        var escaped = library.Replace(@"\", @"\\");
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), $$"""
            "libraryfolders"
            {
                "1"
                {
                    "path" "{{escaped}}"
                }
            }
            """);
        File.WriteAllText(Path.Combine(library, "steamapps", "appmanifest_227300.acf"), "\"installdir\" \"ETS2 prueba\"");
        Assert.Equal(game, SteamLocator.FindInSteam(steam));
    }

    [Fact]
    public void ReaderRepairBacksUpOriginalAndVerifiesTheReplacement()
    {
        using var folder = new Scratch();
        var bin = folder.File("bin/win_x64");
        Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin, "eurotrucks2.exe"), "");
        Assert.True(PluginInstaller.Prepare(folder.Path));
        var plugin = Path.Combine(bin, "plugins", "ets2-discord-telemetry.dll");
        File.WriteAllText(plugin, "old reader");
        PluginInstaller.Maintain(folder.Path, remove: false);
        Assert.Equal("old reader", File.ReadAllText(plugin + ".previous"));
        PluginInstaller.VerifyOwned(plugin, "rencloud-telemetry.dll");
    }

    [Fact]
    public void AutomaticBackupSkipsIdenticalContentAndRestoresOnlySelectedCategory()
    {
        using var folder = new Scratch();
        var data = folder.File("data");
        Directory.CreateDirectory(data);
        var settings = Path.Combine(data, "settings.json");
        var trips = Path.Combine(data, "trips.json");
        File.WriteAllText(settings, JsonSerializer.Serialize(new AppSettings(Sharing: true)));
        File.WriteAllText(trips, JsonSerializer.Serialize(new JournalData([Entry()], [])));
        var backup = folder.File("first.ets2backup");
        Assert.True(LocalData.Backup(backup, data));
        var other = folder.File("other.ets2backup");
        Assert.False(LocalData.Backup(other, data, skipUnchangedFrom: backup));
        Assert.False(File.Exists(other));
        File.WriteAllText(settings, JsonSerializer.Serialize(new AppSettings(Sharing: false)));
        File.WriteAllText(trips, JsonSerializer.Serialize(new JournalData([], [])));
        Assert.True(LocalData.Backup(other, data, skipUnchangedFrom: backup));
        LocalData.Restore(backup, data, new HashSet<string> { "trips" });
        Assert.False(JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(settings))!.Sharing);
        Assert.Single(TripJournal.ReadData(trips).Entries);
    }

    [Fact]
    public async Task StatusPipeDoesNotDispatchWriteCommands()
    {
        using var stopping = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var id = Guid.NewGuid().ToString("N");
        var status = $"ETS2.Tests.{id}.Status";
        var control = $"ETS2.Tests.{id}.Control";
        var server = LocalEnginePipe.ServeAsync((request, _) => Task.FromResult(new LocalEnginePipe.Response(true, Data: request.Action)),
            stopping.Token, status, control);
        try
        {
            for (var i = 0; i < 12; i++) Assert.True((await LocalEnginePipe.SendAsync(new("status"), status)).Ok);
            Assert.True((await LocalEnginePipe.SendAsync(new("mark", Marker: "hello"), control)).Ok);
            using var reader = new NamedPipeClientStream(".", status, PipeDirection.InOut, PipeOptions.Asynchronous);
            await reader.ConnectAsync(stopping.Token);
            var payload = JsonSerializer.SerializeToUtf8Bytes(new LocalEnginePipe.Request("mark", Marker: "blocked"));
            var header = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(header, payload.Length);
            await reader.WriteAsync(header, stopping.Token);
            await reader.WriteAsync(payload, stopping.Token);
            await reader.ReadExactlyAsync(header, stopping.Token);
            var response = new byte[BinaryPrimitives.ReadInt32LittleEndian(header)];
            await reader.ReadExactlyAsync(response, stopping.Token);
            Assert.Equal("read-only", JsonSerializer.Deserialize<LocalEnginePipe.Response>(response)?.Error);
        }
        finally
        {
            await stopping.CancelAsync();
            await server;
        }
    }

    [Fact]
    public void ContextRulesHideCompanyAndClearAnEmptyPresenceOnReconnect()
    {
        var snapshot = Freight(1) with { Signals = Freight(1).Signals! with { OriginCompany = "Depot", TrailerType = "curtainside" } };
        var format = new PhaseTemplate("{origin_company}", "{trailer_type}");
        var settings = new AppSettings();
        Assert.Equal("Depot", PresenceFormatter.FormatWithTemplate(snapshot, "Paris", settings, "FR", format).RawFirst);
        var hidden = new EngineOptions(JourneyRules: new() { ["delivery"] = new(Route: false, Cargo: false) })
            .ApplyDiscordRule(settings, snapshot);
        var result = PresenceFormatter.FormatWithTemplate(snapshot, "Paris", hidden, "FR", format);
        Assert.Equal("", result.RawFirst);
        Assert.Equal("", result.RawSecond);
        var publication = new PresencePublication();
        Assert.False(publication.ShouldSend(null, 0));
        Assert.True(publication.ShouldSend(null, 1));
        Assert.False(publication.ShouldSend(null, 1));
        Assert.True(publication.ShouldSend(null, 2));
    }

    private static TelemetrySnapshot Freight(ulong tick, float odometer = 500) =>
        new(false, true, "Machinery", "Paris", "Berlin", 1000, 2000, 80_000, 12, tick,
            PlannedDistanceKm: 120, Signals: new(900, 0, false, false, true, false, false, false,
                12, odometer, 200, 0, "machinery|paris|warehouse|berlin|depot"), Truck: new("Volvo", "FH", 102, 600));

    private static TelemetrySnapshot Complete(TelemetrySnapshot trip, ulong tick, uint when, bool raised = true) =>
        trip with { RenderTime = tick, OnJob = false, Signals = trip.Signals! with
        {
            FinishedAt = when, Delivered = raised, DeliveredRevenue = 45000, DeliveredKm = 100
        } };

    private static TripEntry Entry() => new(Guid.NewGuid(), "job-900", "Paris", "Berlin", "Machinery",
        Origin.AddHours(-1), Origin, "delivered", 20, 500, JobIdentity: "same-job");

    private sealed class Scratch : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("ets2-engine-").FullName;
        public string File(string name) => System.IO.Path.Combine(Path, name);
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
