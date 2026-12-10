namespace Ets2DiscordPresence;

internal static class JournalStatistics
{
    internal sealed record RevenueGroup(string Name, int Jobs, long Revenue, double Km)
    {
        public double? PerKm => Km > 0 ? Revenue / Km : null;
    }

    public static object Compare(IEnumerable<TripEntry> entries, DateOnly from, DateOnly to)
    {
        var days = to.DayNumber - from.DayNumber + 1;
        if (days <= 0 || days > 3660 || from.DayNumber < days) throw new ArgumentOutOfRangeException(nameof(from));
        var source = entries.ToArray();
        return new { Current = Summarize(source, from, to), Previous = Summarize(source, from.AddDays(-days), from.AddDays(-1)) };
    }

    private static object Summarize(TripEntry[] source, DateOnly from, DateOnly to)
    {
        var journeys = source.Where(entry => entry.Finished is { } end
            && DateOnly.FromDateTime(end.LocalDateTime) >= from && DateOnly.FromDateTime(end.LocalDateTime) <= to).ToArray();
        var delivered = journeys.Where(entry => entry.Result == "delivered").ToArray();
        var withRevenue = delivered.Where(entry => entry.Revenue.HasValue && entry.Km > 0).ToArray();
        var routes = delivered.Where(entry => entry.Origin.Length > 0 && entry.Destination.Length > 0).ToArray();
        var visits = journeys.SelectMany(entry => entry.Measurements?.Countries ?? []).Distinct(StringComparer.Ordinal).Order().ToArray();
        var transit = journeys.SelectMany(entry => (entry.Measurements?.Countries ?? [])
                .Where(country => entry.Result != "delivered" || country != entry.Measurements?.DestinationCountry))
            .Distinct(StringComparer.Ordinal).Order().ToArray();
        var destinations = delivered.Select(entry => entry.Measurements?.DestinationCountry).OfType<string>()
            .Distinct(StringComparer.Ordinal).Order().ToArray();
        return new
        {
            From = from, To = to, Journeys = journeys.Length, Delivered = delivered.Length,
            Km = journeys.Sum(entry => entry.Km), DrivingSeconds = journeys.Sum(entry => entry.DrivingSeconds),
            RevenueByRoute = GroupRevenue(withRevenue.Where(entry => entry.Origin.Length > 0 && entry.Destination.Length > 0),
                entry => $"{entry.Origin} → {entry.Destination}"),
            RevenueByTruck = GroupRevenue(withRevenue, entry => entry.Truck),
            RevenueByCargo = GroupRevenue(withRevenue, entry => entry.Cargo),
            TopRoutes = routes.GroupBy(entry => new { entry.Origin, entry.Destination })
                .Select(group => new { Route = group.Key, Deliveries = group.Count() })
                .OrderByDescending(item => item.Deliveries).ThenBy(item => item.Route.Origin).ThenBy(item => item.Route.Destination).ToArray(),
            CountriesVisited = visits, CountriesPassed = transit, CountriesDelivered = destinations,
            KilometresByTruck = journeys.SelectMany(DistanceByTruck).GroupBy(item => item.Key)
                .OrderBy(group => group.Key).ToDictionary(group => group.Key, group => group.Sum(item => item.Value)),
            DeliveredByCompany = delivered.Where(entry => entry.DestinationCompany is not null)
                .GroupBy(entry => new { Company = entry.DestinationCompany, City = entry.Destination })
                .Select(group => new { group.Key.Company, group.Key.City, Deliveries = group.Count() })
                .OrderByDescending(item => item.Deliveries).ThenBy(item => item.Company).ToArray()
        };
    }

    private static IEnumerable<KeyValuePair<string, double>> DistanceByTruck(TripEntry entry)
    {
        if (entry.Measurements?.TruckKm is { Count: > 0 } measured) return measured;
        return entry.Truck is { Length: > 0 } truck ? [new(truck, entry.Km)] : [];
    }

    private static RevenueGroup[] GroupRevenue(IEnumerable<TripEntry> entries, Func<TripEntry, string?> field) =>
        entries.GroupBy(field, StringComparer.OrdinalIgnoreCase).Where(group => !string.IsNullOrWhiteSpace(group.Key))
            .Select(group => new RevenueGroup(group.Key!, group.Count(), group.Sum(entry => entry.Revenue!.Value), group.Sum(entry => entry.Km)))
            .OrderByDescending(group => group.PerKm).ThenBy(group => group.Name).ToArray();
}
