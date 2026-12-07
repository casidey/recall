using Recall.Models;
using Recall.Models.Enums;

namespace Recall.Domain;

/// <summary>Today's reviews after applying the daily cap.</summary>
public sealed record DailyQueue(
    IReadOnlyList<Problem> Overdue,
    IReadOnlyList<Problem> DueToday,
    IReadOnlyList<Problem> Carried,  // due, but pushed to later days because the cap is full
    int DoneToday,
    int EstimatedSeconds)
{
    public int Left => Overdue.Count + DueToday.Count;
    public IEnumerable<Problem> All => Overdue.Concat(DueToday);
}

/// <summary>Review load for one upcoming day.</summary>
public sealed record ForecastDay(DateOnly Date, int Count, int Overflow);

/// <summary>Builds the "Due Today" queue, time estimates and the 7-day forecast.</summary>
public static class ReviewQueue
{
    private static readonly Dictionary<Difficulty, int> DefaultSeconds = new()
    {
        [Difficulty.Easy] = 10 * 60,
        [Difficulty.Medium] = 20 * 60,
        [Difficulty.Hard] = 35 * 60,
    };

    /// <summary>Memory strength 1–4 from the current interval: under 3 days, under a week, under 3 weeks, longer.</summary>
    public static int Strength(Problem p)
    {
        if (p.Reps == 0 || p.IntervalDays <= 2) return 1;
        if (p.IntervalDays <= 6) return 2;
        if (p.IntervalDays <= 20) return 3;
        return 4;
    }

    /// <summary>Expected review time: average of the last three timed attempts, else first solve, else a default by difficulty.</summary>
    public static int EstimateSeconds(Problem p, IEnumerable<Review> reviews)
    {
        var timed = reviews.Where(r => r.ProblemId == p.Id && r.Seconds != null)
            .OrderByDescending(r => r.ReviewedAt).Take(3).Select(r => r.Seconds!.Value).ToList();
        if (timed.Count > 0) return (int)Math.Round(timed.Average());
        return p.FirstSolveSeconds ?? DefaultSeconds[p.Difficulty];
    }

    public static bool IsDue(Problem p, DateOnly today) => p.DueOn <= today;

    /// <summary>Order for reviewing: most overdue first, then weakest memory, then lowest last rating.</summary>
    public static IOrderedEnumerable<Problem> OrderForReview(IEnumerable<Problem> problems, DateOnly today)
        => problems
            .OrderByDescending(p => Math.Max(0, Dates.DaysBetween(p.DueOn, today)))
            .ThenBy(Strength)
            .ThenBy(p => p.LastRating ?? 0);

    public static HashSet<Guid> ReviewedOn(IEnumerable<Review> reviews, DateOnly day, TimeZoneInfo zone)
        => reviews.Where(r => Dates.LocalDate(r.ReviewedAt, zone) == day).Select(r => r.ProblemId).ToHashSet();

    /// <summary>Today's queue under the daily cap. Problems already reviewed today count toward the cap.</summary>
    public static DailyQueue Build(IReadOnlyList<Problem> problems, IReadOnlyList<Review> reviews, DateOnly today, int dailyCap, TimeZoneInfo zone)
    {
        var done = ReviewedOn(reviews, today, zone).Count;
        var due = OrderForReview(problems.Where(p => IsDue(p, today)), today).ToList();
        var room = Math.Max(0, dailyCap - done);
        var shown = due.Take(room).ToList();
        return new DailyQueue(
            Overdue: shown.Where(p => p.DueOn < today).ToList(),
            DueToday: shown.Where(p => p.DueOn == today).ToList(),
            Carried: due.Skip(room).ToList(),
            DoneToday: done,
            EstimatedSeconds: shown.Sum(p => EstimateSeconds(p, reviews)));
    }

    /// <summary>Weakest due problems that fit in a time budget (for "Quick 30 min").</summary>
    public static List<Problem> QuickSession(IReadOnlyList<Problem> problems, IReadOnlyList<Review> reviews, DateOnly today, int budgetSeconds)
    {
        var due = OrderForReview(problems.Where(p => IsDue(p, today)), today).OrderBy(Strength).ToList();
        var picked = new List<Problem>();
        var used = 0;
        foreach (var p in due)
        {
            var t = EstimateSeconds(p, reviews);
            if (used + t > budgetSeconds && picked.Count > 0) continue;
            picked.Add(p);
            used += t;
            if (used >= budgetSeconds) break;
        }
        return picked;
    }

    /// <summary>Review load for the next <paramref name="days"/> days, with overflow above the daily cap moved forward.</summary>
    public static List<ForecastDay> Forecast(IReadOnlyList<Problem> problems, IReadOnlyList<Review> reviews, DateOnly today, int dailyCap, TimeZoneInfo zone, int days = 7)
    {
        var done = ReviewedOn(reviews, today, zone).Count;
        var result = new List<ForecastDay>();
        var carry = 0;
        for (var i = 0; i < days; i++)
        {
            var date = today.AddDays(i);
            var raw = problems.Count(p => i == 0 ? p.DueOn <= date : p.DueOn == date) + carry;
            var cap = i == 0 ? Math.Max(0, dailyCap - done) : dailyCap;
            var count = Math.Min(raw, cap);
            carry = raw - count;
            result.Add(new ForecastDay(date, count, carry));
        }
        return result;
    }
}
