namespace Ets2DiscordPresence;

internal sealed record EngineOptions(
    bool DescribeActivity = true, Dictionary<string, PublicationRule>? JourneyRules = null,
    bool? ObsShareRoute = null, bool? ObsShareDistance = null, bool ObsShareProgress = false,
    bool ObsShareFuel = false, bool ObsShareEta = false,
    bool LogJourneys = true, bool KeepJournalLocations = true,
    int BufferSeconds = 0, bool RecordOnPickup = false, int RecordingLeadSeconds = 0, int RecordingTailSeconds = 0,
    int? FavoriteRetentionDays = null, int? RecoveredRetentionDays = null,
    bool SessionReports = false, bool LocalReadApi = false, bool LocalReadRoute = false,
    bool LocalReadSpeed = false, bool LocalReadFuel = false)
{
    public AppSettings ApplyDiscordRule(AppSettings settings, TelemetrySnapshot? trip)
    {
        if (JourneyRules?.GetValueOrDefault(Kind(trip)) is not { } rule) return settings;

        // Rules only remove data already allowed by the publication profile.
        return settings with
        {
            ShowCargo = settings.ShowCargo && rule.Cargo,
            ShowRoute = settings.ShowRoute && rule.Route,
            ShowCity = settings.ShowCity && rule.Location,
            ShowCountry = settings.SharesCountry && rule.Location,
            ShowDistance = settings.ShowDistance && rule.Distance
        };
    }

    public bool SharesJourney(TelemetrySnapshot? trip) => JourneyRules?.GetValueOrDefault(Kind(trip))?.Enabled != false;

    private static string Kind(TelemetrySnapshot? trip) =>
        trip is null ? "" : trip.Coach ? "coach" : trip.OnJob ? "delivery" : "free";
}

internal sealed record PublicationRule(bool Enabled = true, bool Cargo = true,
    bool Route = true, bool Location = true, bool Distance = true);

internal sealed record DriverEngineProfile(bool ReaderDisabled, bool Sharing, string DiscordMode,
    DiscordProfile Publication, Dictionary<string, DiscordProfile>? Modes, EngineOptions? Engine,
    bool AutoRecord, bool JournalFreeDrive, string? CityCatalog)
{
    public static DriverEngineProfile Capture(AppSettings settings) => new(settings.ReaderDisabled, settings.Sharing,
        settings.Features.DiscordMode, DiscordProfile.Capture(settings), settings.Features.DiscordProfiles, settings.Features.Engine,
        settings.Features.AutoRecord, settings.Features.JournalFreeDrive, settings.CityCatalog);

    public AppSettings Apply(AppSettings settings)
    {
        var updated = Publication.Apply(settings);
        return updated with
        {
            ReaderDisabled = ReaderDisabled, Sharing = Sharing, CityCatalog = CityCatalog,
            Options = updated.Features with { DiscordMode = DiscordMode, DiscordProfiles = Modes, Engine = Engine,
                AutoRecord = AutoRecord, JournalFreeDrive = JournalFreeDrive }
        };
    }
}
