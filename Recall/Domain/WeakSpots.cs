using Recall.Models;
using Recall.Models.Enums;

namespace Recall.Domain;

public enum HeatAxis { Technique, Structure }

public enum HeatLevel { None, Weak, Shaky, Okay, Good, Strong }

/// <summary>One tag × difficulty cell of the weak-spot heatmap.</summary>
public sealed record HeatCell(
    string Tag,
    Difficulty Difficulty,
    double? Retention,   // share of reviews rated Solid/Easy; null when there are too few reviews
    int Reviews,
    int Lapses,
    IReadOnlyList<Guid> ProblemIds)
{
    public string Key => $"{Tag}|{Difficulty}";
}

public sealed record HeatRow(string Tag, IReadOnlyList<HeatCell> Cells);

/// <summary>Retention by tag and difficulty, and the weakest cells.</summary>
public static class WeakSpots
{
    /// <summary>Cells with fewer reviews than this are shown as "not enough data".</summary>
    public const int MinReviews = 3;

    public static readonly IReadOnlyList<Difficulty> Difficulties = new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard };

    public static IReadOnlyList<string> TagsFor(Problem p, HeatAxis axis) => axis == HeatAxis.Technique ? p.Techniques : p.Structures;

    /// <summary>Retention for each tag × difficulty over the last <paramref name="windowDays"/> (all time when null).</summary>
    public static List<HeatRow> Heatmap(
        IReadOnlyList<Problem> problems, IReadOnlyList<Review> reviews, HeatAxis axis, DateOnly today, TimeZoneInfo zone,
        int? windowDays = 90, int maxRows = 10)
    {
        DateOnly? start = windowDays is int w ? today.AddDays(-w + 1) : null;
        var byProblem = reviews
            .Where(r => start is null || Dates.LocalDate(r.ReviewedAt, zone) >= start)
            .GroupBy(r => r.ProblemId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var tags = problems.SelectMany(p => TagsFor(p, axis))
            .GroupBy(t => t)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Take(maxRows)
            .Select(g => g.Key);

        return tags.Select(tag => new HeatRow(tag, Difficulties.Select(difficulty =>
        {
            var ps = problems.Where(p => p.Difficulty == difficulty && TagsFor(p, axis).Contains(tag)).ToList();
            var rs = ps.SelectMany(p => byProblem.TryGetValue(p.Id, out var list) ? list : new List<Review>()).ToList();
            var good = rs.Count(r => r.Effective >= Rating.Solid);
            return new HeatCell(
                tag, difficulty,
                rs.Count >= MinReviews ? (double)good / rs.Count : null,
                rs.Count,
                rs.Count(r => r.Effective == Rating.Forgot),
                ps.Select(p => p.Id).ToList());
        }).ToList())).ToList();
    }

    /// <summary>Cells with data, weakest first.</summary>
    public static List<HeatCell> Weakest(IEnumerable<HeatRow> rows, int limit = 3)
        => rows.SelectMany(r => r.Cells)
            .Where(c => c.Retention != null && c.ProblemIds.Count > 0)
            .OrderBy(c => c.Retention).ThenByDescending(c => c.Lapses)
            .Take(limit).ToList();

    public static HeatLevel Level(double? retention) => retention switch
    {
        null => HeatLevel.None,
        < 0.3 => HeatLevel.Weak,
        < 0.5 => HeatLevel.Shaky,
        < 0.7 => HeatLevel.Okay,
        < 0.85 => HeatLevel.Good,
        _ => HeatLevel.Strong,
    };
}
