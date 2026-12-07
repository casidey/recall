using Recall.Domain;

namespace Recall.Tests;

public class LeetCodeAndSampleTests
{
    [Theory]
    [InlineData("https://leetcode.com/problems/two-sum/description/", "two-sum")]
    [InlineData("coin-change", "coin-change")]
    [InlineData("hello", null)]
    public void ParsesSlugs(string input, string? expected) => Assert.Equal(expected, LeetCodeSlug.Parse(input));

    [Fact]
    public void MakesATitleFromASlug()
        => Assert.Equal("Best Time to Buy and Sell Stock II", LeetCodeSlug.TitleFromSlug("best-time-to-buy-and-sell-stock-ii"));

    [Fact]
    public void MapsLeetCodeTags()
    {
        var (structures, techniques) = Tags.MapLeetCode(new[] { "Binary Tree", "Depth-First Search", "Dynamic Programming", "Foo" });
        Assert.Equal(new[] { "Tree" }, structures);
        Assert.Equal(new[] { "DFS", "Dynamic programming", "Foo" }, techniques);
    }

    [Fact]
    public void SampleLibraryMatchesTheDashboardDesign()
    {
        var today = TestData.Today;
        var lib = SampleLibrary.Build(today, TestData.Utc, Guid.NewGuid());
        var q = ReviewQueue.Build(lib.Problems, lib.Reviews, today, 10, TestData.Utc);
        Assert.Single(q.Overdue);
        Assert.Equal(5, q.DueToday.Count);
        Assert.Equal(2, q.DoneToday);
        Assert.True(Stats.CurrentStreak(lib.Reviews, today, TestData.Utc) >= 12);
        Assert.NotEmpty(WeakSpots.Weakest(WeakSpots.Heatmap(lib.Problems, lib.Reviews, HeatAxis.Technique, today, TestData.Utc)));
    }
}
