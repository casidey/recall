using Recall.Models;
using Recall.Models.Enums;

namespace Recall.Domain;

/// <summary>Streaks and retention for the dashboard.</summary>
public static class Stats
{
    private static HashSet<DateOnly> ActiveDays(IEnumerable<Review> reviews, TimeZoneInfo zone)
        => reviews.Select(r => Dates.LocalDate(r.ReviewedAt, zone)).ToHashSet();

    /// <summary>Consecutive days with at least one review, ending today (or yesterday if nothing yet today).</summary>
    public static int CurrentStreak(IEnumerable<Review> reviews, DateOnly today, TimeZoneInfo zone)
    {
        var days = ActiveDays(reviews, zone);
        var d = days.Contains(today) ? today : today.AddDays(-1);
        var n = 0;
        while (days.Contains(d))
        {
            n++;
            d = d.AddDays(-1);
        }
        return n;
    }

    public static int BestStreak(IEnumerable<Review> reviews, TimeZoneInfo zone)
    {
        var best = 0;
        var run = 0;
        DateOnly? prev = null;
        foreach (var d in ActiveDays(reviews, zone).OrderBy(d => d))
        {
            run = prev is DateOnly p && p.AddDays(1) == d ? run + 1 : 1;
            best = Math.Max(best, run);
            prev = d;
        }
        return best;
    }

    /// <summary>The last <paramref name="n"/> days (oldest first) and whether each had a review.</summary>
    public static List<(DateOnly Date, bool Active)> RecentDays(IEnumerable<Review> reviews, DateOnly today, TimeZoneInfo zone, int n = 7)
    {
        var days = ActiveDays(reviews, zone);
        return Enumerable.Range(0, n).Select(i => today.AddDays(i - n + 1)).Select(d => (d, days.Contains(d))).ToList();
    }

    /// <summary>Share of reviews rated Solid or Easy (after caps) in a window ending <paramref name="endOffset"/> days before today. Null if none.</summary>
    public static double? Retention(IEnumerable<Review> reviews, DateOnly today, TimeZoneInfo zone, int windowDays = 30, int endOffset = 0)
    {
        var end = today.AddDays(-endOffset);
        var start = end.AddDays(-windowDays + 1);
        var inWindow = reviews.Where(r =>
        {
            var d = Dates.LocalDate(r.ReviewedAt, zone);
            return d >= start && d <= end;
        }).ToList();
        if (inWindow.Count == 0) return null;
        return (double)inWindow.Count(r => r.Effective >= Rating.Solid) / inWindow.Count;
    }

    /// <summary>Weekly retention for the last <paramref name="weeks"/> weeks, oldest first.</summary>
    public static List<double?> RetentionTrend(IEnumerable<Review> reviews, DateOnly today, TimeZoneInfo zone, int weeks = 8)
    {
        var list = reviews.ToList();
        return Enumerable.Range(0, weeks).Select(i => Retention(list, today, zone, 7, (weeks - 1 - i) * 7)).ToList();
    }
}
