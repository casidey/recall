using Recall.Models;
using Recall.Models.Enums;

namespace Recall.Domain;

/// <summary>An item's place in the schedule: how easy it has been, the current gap, and its history counts.</summary>
public sealed record ScheduleState(double Ease, int IntervalDays, int Reps, int Lapses)
{
    public static ScheduleState New { get; } = new(Scheduler.DefaultEase, 0, 0, 0);

    public static ScheduleState Of(Problem p) => new(p.Ease, p.IntervalDays, p.Reps, p.Lapses);
}

/// <summary>One review attempt as the user reported it.</summary>
public sealed record Attempt(Rating Rating, int HintsUsed, int? Seconds, int? FirstSolveSeconds);

/// <summary>What a review does to the schedule.</summary>
public sealed record ScheduleResult(Rating Rating, IReadOnlyList<string> Reasons, ScheduleState State, DateOnly DueOn);

/// <summary>
/// Scheduling: a modified SM-2.
/// <list type="bullet">
/// <item>1 Forgot → back to 1 day, counts as a lapse, ease drops.</item>
/// <item>2 Struggled → interval grows slightly (×1.2), ease drops a little.</item>
/// <item>3 Solid → interval × ease (ease starts at 2.5).</item>
/// <item>4 Easy → interval × ease × 1.3, ease rises.</item>
/// </list>
/// Before scheduling, the clicked rating is adjusted by what the app observed: opening 2 or more hints caps it at
/// Struggled, and taking over 1.5× the first-solve time lowers Solid/Easy by one step.
/// </summary>
public static class Scheduler
{
    public const double DefaultEase = 2.5;
    public const double MinEase = 1.3;
    public const double MaxEase = 3.0;
    public const int MaxInterval = 365;
    public const int HintCapThreshold = 2;
    public const double SlowFactor = 1.5;

    public static readonly IReadOnlyList<Rating> Ratings = new[] { Rating.Forgot, Rating.Struggled, Rating.Solid, Rating.Easy };

    /// <summary>Highest rating allowed given the number of hints opened.</summary>
    public static Rating MaxAllowedRating(int hintsUsed) => hintsUsed >= HintCapThreshold ? Rating.Struggled : Rating.Easy;

    /// <summary>Applies the hint and time caps. Returns the rating to schedule with and why it changed.</summary>
    public static (Rating Rating, IReadOnlyList<string> Reasons) EffectiveRating(Attempt a)
    {
        var rating = a.Rating;
        var reasons = new List<string>();
        var cap = MaxAllowedRating(a.HintsUsed);
        if (rating > cap)
        {
            rating = cap;
            reasons.Add($"you opened {a.HintsUsed} hints");
        }
        if (rating >= Rating.Solid && a.Seconds is int s && a.FirstSolveSeconds is int first && first > 0 && s > first * SlowFactor)
        {
            rating--;
            reasons.Add("it took over 1.5× your first solve");
        }
        return (rating, reasons);
    }

    /// <summary>Days until the next review for each rating, before random spread. Always increasing from Forgot to Easy.</summary>
    public static IReadOnlyDictionary<Rating, int> PreviewIntervals(ScheduleState s)
    {
        var prev = s.Reps == 0 ? 0 : s.IntervalDays;
        var struggled = prev == 0 ? 2 : Math.Max(2, Round(prev * 1.2));
        var solid = Math.Max(struggled + 1, prev == 0 ? 3 : Round(prev * s.Ease));
        var easy = Math.Max(solid + 1, prev == 0 ? 6 : Round(prev * s.Ease * 1.3));
        return new Dictionary<Rating, int>
        {
            [Rating.Forgot] = 1,
            [Rating.Struggled] = Math.Min(MaxInterval, struggled),
            [Rating.Solid] = Math.Min(MaxInterval, solid),
            [Rating.Easy] = Math.Min(MaxInterval, easy),
        };
    }

    /// <summary>The schedule after a review with the given (already capped) rating.</summary>
    public static ScheduleState NextState(ScheduleState s, Rating rating)
    {
        var interval = PreviewIntervals(s)[rating];
        return rating switch
        {
            Rating.Forgot => new ScheduleState(ClampEase(s.Ease - 0.2), interval, 0, s.Lapses + 1),
            Rating.Struggled => new ScheduleState(ClampEase(s.Ease - 0.15), interval, s.Reps + 1, s.Lapses),
            Rating.Solid => new ScheduleState(s.Ease, interval, s.Reps + 1, s.Lapses),
            _ => new ScheduleState(ClampEase(s.Ease + 0.15), interval, s.Reps + 1, s.Lapses),
        };
    }

    /// <summary>
    /// Random spread so problems logged together don't all come due together.
    /// Intervals under 3 days are left alone; longer ones move by up to ±5% (at least ±1 day).
    /// </summary>
    public static int FuzzDays(int intervalDays, Random random)
    {
        if (intervalDays < 3) return 0;
        var range = Math.Max(1, Round(intervalDays * 0.05));
        return random.Next(-range, range + 1);
    }

    /// <summary>The full step: apply caps, compute the next state and the next due date.</summary>
    public static ScheduleResult Schedule(ScheduleState current, Attempt attempt, DateOnly today, Random? random = null)
    {
        var (rating, reasons) = EffectiveRating(attempt);
        var state = NextState(current, rating);
        var days = Math.Max(1, state.IntervalDays + FuzzDays(state.IntervalDays, random ?? Random.Shared));
        return new ScheduleResult(rating, reasons, state, today.AddDays(days));
    }

    /// <summary>Writes a schedule result onto a problem.</summary>
    public static void Apply(Problem p, ScheduleResult r, int hintsUsed, DateTime reviewedAtUtc)
    {
        p.Ease = r.State.Ease;
        p.IntervalDays = r.State.IntervalDays;
        p.Reps = r.State.Reps;
        p.Lapses = r.State.Lapses;
        p.DueOn = r.DueOn;
        p.LastRating = (int)r.Rating;
        p.LastHintsUsed = hintsUsed;
        p.LastReviewedAt = reviewedAtUtc;
    }

    private static double ClampEase(double e) => Math.Clamp(Math.Round(e, 2), MinEase, MaxEase);

    private static int Round(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);
}
