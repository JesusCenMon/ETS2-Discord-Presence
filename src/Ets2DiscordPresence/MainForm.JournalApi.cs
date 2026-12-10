using System.Globalization;
using System.Text.Json;

namespace Ets2DiscordPresence;

internal sealed partial class MainForm
{
    private sealed record JournalQueryKey(bool Trash, string Search, string Result,
        string Kind, bool Favorites, string Sort, bool Descending);
    private readonly object journalQueryLock = new();
    private (TripJournal.ReadSnapshot Snapshot, JournalQueryKey Key, TripEntry[] Entries)? journalQueryCache;
    private (TripJournal.ReadSnapshot Snapshot, DateTime Day, bool English, object Value)? journalAnalyticsCache;
    private (TripJournal.ReadSnapshot Snapshot, DateTime Day, JournalTotals Value)? journalTotalsCache;

    private sealed record JournalTotals(double TotalKm, double TotalSeconds, double WeekKm, double MonthKm,
        int MonthDeliveries, double TotalFuel, long TotalRevenue, int Delivered, int Coach, int Free, int Cancelled, int Countries);

    private JournalTotals GetJournalTotals(DateTime nowLocal)
    {
        var snapshot = journal.ReadForQueries();
        if (journalTotalsCache is { } cached && ReferenceEquals(cached.Snapshot, snapshot) && cached.Day == nowLocal.Date)
            return cached.Value;

        var weekStart = StartOfWeek(nowLocal);
        var monthStart = new DateTime(nowLocal.Year, nowLocal.Month, 1);
        double totalKm = 0, totalSeconds = 0, weekKm = 0, monthKm = 0, totalFuel = 0;
        long totalRevenue = 0;
        int monthDeliveries = 0, delivered = 0, coach = 0, free = 0, cancelled = 0;
        var countries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in snapshot.Entries)
        {
            totalKm += entry.Km;
            totalSeconds += entry.DrivingSeconds;
            totalFuel += entry.FuelLitres;
            totalRevenue += entry.Revenue ?? 0;
            if (entry.JourneyType == "coach") coach++;
            else if (entry.JourneyType == "free") free++;
            if (entry.Result == "delivered") delivered++;
            else if (entry.Result == "cancelled") cancelled++;
            var stamp = (entry.Finished ?? entry.Started).ToLocalTime().DateTime;
            if (stamp >= weekStart) weekKm += entry.Km;
            if (stamp >= monthStart)
            {
                monthKm += entry.Km;
                if (entry.Result == "delivered") monthDeliveries++;
            }
            if (entry.Measurements?.Countries is { } visited) countries.UnionWith(visited);
        }

        var totals = new JournalTotals(totalKm, totalSeconds, weekKm, monthKm, monthDeliveries, totalFuel,
            totalRevenue, delivered, coach, free, cancelled, countries.Count);
        journalTotalsCache = (snapshot, nowLocal.Date, totals);
        return totals;
    }

    private async Task<UiServer.HttpResponseData> HandleJournalGetAsync(Dictionary<string, string> query)
    {
        var showTrash = query.TryGetValue("trash", out var tr) && tr == "1";
        var q = query.TryGetValue("q", out var qv) ? qv.Trim() : "";
        var resultFilter = query.TryGetValue("result", out var rf) ? rf : "all";
        var kindFilter = query.TryGetValue("kind", out var kf) ? kf : "all";
        var favoritesOnly = query.TryGetValue("favorites", out var fav) && fav == "1";
        var sort = query.TryGetValue("sort", out var sf) ? sf : "date";
        var desc = !query.TryGetValue("desc", out var df) || df != "0";
        var page = query.TryGetValue("page", out var pf) && int.TryParse(pf, out var pNum) ? Math.Max(1, pNum) : 1;
        var pageSize = query.TryGetValue("pageSize", out var psf) && int.TryParse(psf, out var psNum) ? Math.Clamp(psNum, 10, 500) : 50;

        var (snapshot, english) = await RunOnUiAsync(() => (journal.ReadForQueries(), English)).ConfigureAwait(false);
        var key = new JournalQueryKey(showTrash, q, resultFilter, kindFilter, favoritesOnly, sort, desc);
        var (filtered, analytics) = GetJournalPageData(snapshot, key, english);
        var offset = (int)Math.Min((page - 1L) * pageSize, filtered.Length);
        var data = new
        {
            total = filtered.Length,
            activeTotal = snapshot.Entries.Length,
            trashTotal = snapshot.Trash.Length,
            page,
            pageSize,
            items = filtered.Skip(offset).Take(pageSize).Select(MapTripEntry).ToArray(),
            analytics
        };
        return UiServer.Json(200, data);
    }

    private (TripEntry[] Entries, object Analytics) GetJournalPageData(
        TripJournal.ReadSnapshot snapshot, JournalQueryKey key, bool english)
    {
        lock (journalQueryLock)
        {
            var today = DateTime.Today;
            var analytics = journalAnalyticsCache is { } cached && ReferenceEquals(cached.Snapshot, snapshot)
                && cached.Day == today && cached.English == english
                ? cached.Value
                : BuildJournalAnalytics(snapshot.Entries, today, english);
            journalAnalyticsCache = (snapshot, today, english, analytics);
            if (journalQueryCache is { } selection && ReferenceEquals(selection.Snapshot, snapshot) && selection.Key == key)
                return (selection.Entries, analytics);

            var (showTrash, q, resultFilter, kindFilter, favoritesOnly, sort, desc) = key;
            var all = showTrash ? snapshot.Trash : snapshot.Entries;
            IEnumerable<TripEntry> seq = all;
            if (!string.IsNullOrEmpty(q))
                seq = seq.Where(e =>
                    e.Origin.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    e.Destination.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    e.Cargo.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    e.Notes.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    e.Tags.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    (e.Truck?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false));

            if (resultFilter is "delivered" or "cancelled" or "ended")
                seq = seq.Where(e => string.Equals(e.Result, resultFilter, StringComparison.OrdinalIgnoreCase));

            if (kindFilter is "delivery" or "coach" or "free")
                seq = seq.Where(e => string.Equals(e.JourneyType ?? "delivery", kindFilter, StringComparison.OrdinalIgnoreCase));

            if (favoritesOnly)
                seq = seq.Where(e => e.Favorite);

            seq = (sort, desc) switch
            {
                ("km", false) => seq.OrderBy(e => e.Km),
                ("km", true) => seq.OrderByDescending(e => e.Km),
                ("duration", false) => seq.OrderBy(e => e.DrivingSeconds),
                ("duration", true) => seq.OrderByDescending(e => e.DrivingSeconds),
                ("cargo", false) => seq.OrderBy(e => e.Cargo, StringComparer.CurrentCultureIgnoreCase),
                ("cargo", true) => seq.OrderByDescending(e => e.Cargo, StringComparer.CurrentCultureIgnoreCase),
                ("date", false) => seq.OrderBy(e => e.Finished ?? e.Started),
                _ => seq.OrderByDescending(e => e.Finished ?? e.Started)
            };

            var filtered = seq.ToArray();
            journalQueryCache = (snapshot, key, filtered);
            return (filtered, analytics);
        }
    }

    private static object BuildJournalAnalytics(TripEntry[] activeEntries, DateTime today, bool english)
    {
        var topRoutes = activeEntries
            .Where(e => !string.IsNullOrWhiteSpace(e.Origin) && !string.IsNullOrWhiteSpace(e.Destination))
            .GroupBy(e => $"{e.Origin} → {e.Destination}")
            .OrderByDescending(g => g.Sum(x => x.Km))
            .Take(6)
            .Select(g => new { route = g.Key, count = g.Count(), km = Math.Round(g.Sum(x => x.Km), 1) })
            .ToArray();

        var topCargoes = activeEntries
            .Where(e => !string.IsNullOrWhiteSpace(e.Cargo))
            .GroupBy(e => e.Cargo)
            .OrderByDescending(g => g.Count())
            .Take(6)
            .Select(g => new { cargo = g.Key, count = g.Count(), km = Math.Round(g.Sum(x => x.Km), 1) })
            .ToArray();

        var topTrucks = activeEntries
            .Where(e => !string.IsNullOrWhiteSpace(e.Truck))
            .GroupBy(e => e.Truck!)
            .OrderByDescending(g => g.Sum(x => x.Km))
            .Take(6)
            .Select(g => new { truck = g.Key, count = g.Count(), km = Math.Round(g.Sum(x => x.Km), 1) })
            .ToArray();

        var countryCounts = activeEntries
            .SelectMany(e => e.Measurements?.Countries ?? [])
            .GroupBy(c => c)
            .OrderByDescending(g => g.Count())
            .Take(10)
            .Select(g => new { code = g.Key, name = Countries.Name(g.Key, english) ?? g.Key, count = g.Count() })
            .ToArray();

        var firstDay = today.AddDays(-13);
        var kilometers = new double[14];
        var trips = new int[14];
        foreach (var entry in activeEntries)
        {
            var index = ((entry.Finished ?? entry.Started).ToLocalTime().Date - firstDay).Days;
            if ((uint)index >= 14) continue;
            kilometers[index] += entry.Km;
            trips[index]++;
        }
        var dailySeries = Enumerable.Range(0, 14).Select(index => new
        {
            label = firstDay.AddDays(index).ToString("MM/dd", CultureInfo.InvariantCulture),
            km = Math.Round(kilometers[index], 1),
            trips = trips[index]
        }).ToArray();
        return new { topRoutes, topCargoes, topTrucks, countries = countryCounts, dailySeries };
    }

    private async Task<UiServer.HttpResponseData> HandleJournalPostAsync(string body)
    {
        using var doc = ParseJsonBody(body);
        if (doc is null || !TryString(doc.RootElement, "op", out var op))
            return UiServer.Json(400, new { error = "Missing op" });
        var root = doc.RootElement;

        var res = await RunOnUiAsync<object>(() =>
        {
            switch (op)
            {
                case "update":
                {
                    if (!TryString(root, "id", out var idStr) || !Guid.TryParse(idStr, out var id))
                        return new { ok = false, error = "Invalid id" };
                    var notes = TryString(root, "notes", out var n) ? n : "";
                    var tags = TryString(root, "tags", out var t) ? t : "";
                    var fav = TryBool(root, "favorite", out var f) && f;
                    return new { ok = journal.UpdateDetails(id, notes, tags, fav) };
                }
                case "remove":
                {
                    if (!TryString(root, "id", out var idStr) || !Guid.TryParse(idStr, out var id))
                        return new { ok = false, error = "Invalid id" };
                    var removed = journal.Remove(id);
                    BroadcastState();
                    return new { ok = removed };
                }
                case "restore":
                {
                    if (!TryString(root, "id", out var idStr) || !Guid.TryParse(idStr, out var id))
                        return new { ok = false, error = "Invalid id" };
                    var restored = journal.Restore(id);
                    BroadcastState();
                    return new { ok = restored };
                }
                case "bulk":
                {
                    if (!root.TryGetProperty("ids", out var idsEl) || idsEl.ValueKind != JsonValueKind.Array)
                        return new { ok = false, error = "Invalid ids" };
                    var ids = idsEl.EnumerateArray().Select(e => Guid.TryParse(e.GetString(), out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToArray();
                    var tag = TryString(root, "tag", out var tg) && !string.IsNullOrWhiteSpace(tg) ? tg : null;
                    var fav = TryBool(root, "favorite", out var f) && f;
                    return new { ok = journal.EditMany(ids, tag, fav) };
                }
                case "move":
                {
                    if (!root.TryGetProperty("ids", out var idsEl) || idsEl.ValueKind != JsonValueKind.Array)
                        return new { ok = false, error = "Invalid ids" };
                    var ids = idsEl.EnumerateArray().Select(e => Guid.TryParse(e.GetString(), out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToArray();
                    var targetDriver = TryString(root, "targetDriver", out var td) ? td.Trim() : "";
                    var target = new TripJournal(LocalData.JournalPath(targetDriver));
                    var moved = journal.MoveMany(ids, target);
                    BroadcastState();
                    return new { ok = moved };
                }
                case "export":
                {
                    using var picker = new SaveFileDialog
                    {
                        Filter = "CSV (*.csv)|*.csv",
                        FileName = $"ETS2-Trips-{DateTime.Today:yyyy-MM-dd}.csv"
                    };
                    if (picker.ShowDialog(this) != DialogResult.OK) return new { ok = true, cancelled = true };
                    TripJournal.Export(picker.FileName, journal.Entries, English);
                    ShowStatusToast(L("Diario exportado a CSV", "Journal exported to CSV"));
                    return new { ok = true, exported = journal.Entries.Count };
                }
                default:
                    return new { ok = false, error = "Unknown op" };
            }
        }).ConfigureAwait(false);

        return UiServer.Json(200, res);
    }
}
