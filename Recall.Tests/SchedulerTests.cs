using Recall.Domain;
using Recall.Models.Enums;

namespace Recall.Tests;

public class SchedulerTests
{
    [Fact]
    public void FirstSolveIntervalsAre_1_2_3_6()
    {
        var p = Scheduler.PreviewIntervals(ScheduleState.New);
        Assert.Equal(1, p[Rating.Forgot]);
        Assert.Equal(2, p[Rating.Struggled]);
        Assert.Equal(3, p[Rating.Solid]);
        Assert.Equal(6, p[Rating.Easy]);
    }

    [Fact]
    public void SolidMultipliesTheIntervalByEase()
    {
        var p = Scheduler.PreviewIntervals(new ScheduleState(2.5, 3, 2, 0));
        Assert.Equal(8, p[Rating.Solid]);
        Assert.True(p[Rating.Forgot] < p[Rating.Struggled] && p[Rating.Struggled] < p[Rating.Solid] && p[Rating.Solid] < p[Rating.Easy]);
    }

    [Fact]
    public void ForgotResetsAndCountsALapse()
    {
        var s = Scheduler.NextState(new ScheduleState(2.5, 20, 4, 1), Rating.Forgot);
        Assert.Equal(new ScheduleState(2.3, 1, 0, 2), s);
    }

    [Fact]
    public void EaseNeverFallsBelowTheMinimum()
    {
        var s = Scheduler.NextState(Scheduler.NextState(new ScheduleState(1.35, 5, 3, 0), Rating.Forgot), Rating.Forgot);
        Assert.Equal(Scheduler.MinEase, s.Ease);
    }

    [Fact]
    public void TwoHintsCapTheRatingAtStruggled()
    {
        Assert.Equal(Rating.Struggled, Scheduler.EffectiveRating(new Attempt(Rating.Easy, 2, null, null)).Rating);
        Assert.Equal(Rating.Easy, Scheduler.EffectiveRating(new Attempt(Rating.Easy, 1, null, null)).Rating);
    }

    [Fact]
    public void BeingMuchSlowerThanTheFirstSolveLowersSolidOrEasy()
    {
        var r = Scheduler.EffectiveRating(new Attempt(Rating.Solid, 0, 1000, 600));
        Assert.Equal(Rating.Struggled, r.Rating);
        Assert.Single(r.Reasons);
        Assert.Equal(Rating.Struggled, Scheduler.EffectiveRating(new Attempt(Rating.Struggled, 0, 1000, 600)).Rating);
    }

    [Fact]
    public void FuzzStaysWithinFivePercentAndSkipsShortIntervals()
    {
        Assert.Equal(0, Scheduler.FuzzDays(2, new Random(1)));
        var random = new Random(7);
        for (var i = 0; i < 200; i++)
            Assert.InRange(Scheduler.FuzzDays(100, random), -5, 5);
    }

    [Fact]
    public void ScheduleSetsTheDueDateFromToday()
    {
        // 3 days, give or take one day of spread.
        var r = Scheduler.Schedule(ScheduleState.New, new Attempt(Rating.Solid, 0, 600, null), TestData.Today, new Random(3));
        Assert.Equal(3, r.State.IntervalDays);
        Assert.InRange(Dates.DaysBetween(TestData.Today, r.DueOn), 2, 4);
    }
}
