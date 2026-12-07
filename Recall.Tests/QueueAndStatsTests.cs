using Recall.Domain;
using Recall.Models.Enums;

namespace Recall.Tests;

public class QueueAndStatsTests
{
    private static readonly DateOnly Today = TestData.Today;

    [Fact]
    public void DailyCapCarriesTheRest()
    {
        var problems = Enumerable.Range(0, 12).Select(i => TestData.Problem(p => p.DueOn = Today.AddDays(-(i % 3)))).ToList();
        var q = ReviewQueue.Build(problems, new List<Models.Review>(), Today, 10, TestData.Utc);
        Assert.Equal(10, q.Left);
        Assert.Equal(2, q.Carried.Count);
    }

    [Fact]
    public void ForecastMovesOverflowToTheNextDay()
    {
        var problems = Enumerable.Range(0, 12).Select(_ => TestData.Problem(p => p.DueOn = Today.AddDays(1))).ToList();
        var f = ReviewQueue.Forecast(problems, new List<Models.Review>(), Today, 10, TestData.Utc);
        Assert.Equal(10, f[1].Count);
        Assert.Equal(2, f[2].Count);
    }

    [Fact]
    public void StrengthFollowsTheInterval()
    {
        Assert.Equal(1, ReviewQueue.Strength(TestData.Problem(p => p.IntervalDays = 1)));
        Assert.Equal(4, ReviewQueue.Strength(TestData.Problem(p => { p.IntervalDays = 30; p.Reps = 5; })));
    }

    [Fact]
    public void StreakRetentionAndHeatmap()
    {
        var p = TestData.Problem(x => x.Difficulty = Difficulty.Hard);
        var reviews = Enumerable.Range(0, 4)
            .Select(i => TestData.Review(p.Id, Today.AddDays(-i), i == 0 ? Rating.Forgot : Rating.Solid))
            .ToList();

        Assert.Equal(4, Stats.CurrentStreak(reviews, Today, TestData.Utc));
        Assert.Equal(0.75, Stats.Retention(reviews, Today, TestData.Utc));

        var rows = WeakSpots.Heatmap(new[] { p }, reviews, HeatAxis.Technique, Today, TestData.Utc);
        var cell = rows[0].Cells.Single(c => c.Difficulty == Difficulty.Hard);
        Assert.Equal(0.75, cell.Retention);
        Assert.Equal(1, cell.Lapses);
        Assert.Equal("Dynamic programming", WeakSpots.Weakest(rows)[0].Tag);
    }
}
