using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

public class VisitorCounterTests
{
    private sealed class FakeClock : TimeProvider
    {
        private DateTimeOffset _now;

        public FakeClock(DateTimeOffset start) => _now = start;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }

    private static FakeClock NewClock() => new(new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void RecordVisit_CountsPageViewsAndUniqueVisitors()
    {
        var counter = new VisitorCounter(NewClock());

        counter.RecordVisit("visitor-a");
        counter.RecordVisit("visitor-a");
        counter.RecordVisit("visitor-b");

        var stats = counter.GetStats();

        Assert.Equal(3, stats.PageViewsToday);
        Assert.Equal(2, stats.VisitorsToday);
        Assert.Equal(2, stats.TotalVisitors);
    }

    [Fact]
    public void RecordVisit_IgnoresBlankVisitorIds()
    {
        var counter = new VisitorCounter(NewClock());

        counter.RecordVisit("   ");
        counter.RecordVisit(string.Empty);

        var stats = counter.GetStats();

        Assert.Equal(0, stats.PageViewsToday);
        Assert.Equal(0, stats.VisitorsToday);
        Assert.Equal(0, stats.TotalVisitors);
    }

    [Fact]
    public void GetStats_DoesNotRecordAPageView()
    {
        var counter = new VisitorCounter(NewClock());

        counter.RecordVisit("visitor-a");
        counter.GetStats();
        counter.GetStats();

        Assert.Equal(1, counter.GetStats().PageViewsToday);
    }

    [Fact]
    public void VisitorsOnline_PrunesVisitorsOutsideTheActivityWindow()
    {
        var clock = NewClock();
        var counter = new VisitorCounter(clock);

        counter.RecordVisit("visitor-a");
        Assert.Equal(1, counter.GetStats().VisitorsOnline);

        clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Equal(0, counter.GetStats().VisitorsOnline);
        // The visitor is still counted for the day - only the "online now" window expired.
        Assert.Equal(1, counter.GetStats().VisitorsToday);
    }

    [Fact]
    public void VisitorsOnline_KeepsVisitorsActiveWithinTheWindow()
    {
        var clock = NewClock();
        var counter = new VisitorCounter(clock);

        counter.RecordVisit("visitor-a");
        clock.Advance(TimeSpan.FromMinutes(4));
        counter.RecordVisit("visitor-a");

        Assert.Equal(1, counter.GetStats().VisitorsOnline);
    }

    [Fact]
    public void DailyCounters_ResetWhenTheUtcDayChanges()
    {
        var clock = NewClock();
        var counter = new VisitorCounter(clock);

        counter.RecordVisit("visitor-a");
        counter.RecordVisit("visitor-a");
        Assert.Equal(2, counter.GetStats().PageViewsToday);
        Assert.Equal(1, counter.GetStats().VisitorsToday);

        clock.Advance(TimeSpan.FromDays(1));
        counter.RecordVisit("visitor-b");

        var stats = counter.GetStats();

        Assert.Equal(1, stats.PageViewsToday);
        Assert.Equal(1, stats.VisitorsToday);
        // The lifetime total keeps both visitors.
        Assert.Equal(2, stats.TotalVisitors);
    }

    [Fact]
    public void VisitorsToday_DeduplicatesVisitorsSeenAgainTheNextDay()
    {
        var clock = NewClock();
        var counter = new VisitorCounter(clock);

        counter.RecordVisit("visitor-a");
        clock.Advance(TimeSpan.FromDays(1));
        counter.RecordVisit("visitor-a");

        Assert.Equal(1, counter.GetStats().VisitorsToday);
        Assert.Equal(1, counter.GetStats().TotalVisitors);
    }
}
