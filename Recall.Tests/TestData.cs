using Recall.Models;
using Recall.Models.Enums;

namespace Recall.Tests;

internal static class TestData
{
    public static readonly DateOnly Today = new(2026, 12, 1);
    public static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;

    public static Problem Problem(Action<Problem>? edit = null)
    {
        var p = new Problem
        {
            Title = "t", Difficulty = Difficulty.Medium, Structures = new() { "Array" }, Techniques = new() { "Dynamic programming" },
            FirstSolveSeconds = 600, Ease = 2.5, IntervalDays = 3, Reps = 1, LastRating = 3, DueOn = Today,
        };
        edit?.Invoke(p);
        return p;
    }

    public static Review Review(Guid problemId, DateOnly day, Rating rating, int hints = 0) => new()
    {
        ProblemId = problemId,
        ReviewedAt = day.ToDateTime(new TimeOnly(20, 0), DateTimeKind.Utc),
        RawRating = (int)rating,
        RatingValue = (int)rating,
        HintsUsed = hints,
        Seconds = 600,
    };
}
