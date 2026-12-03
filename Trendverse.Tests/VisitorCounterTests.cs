using Microsoft.Extensions.Logging.Abstractions;
using Trendverse.Web.Services.Core;

namespace Trendverse.Tests;

public class VisitorCounterTests
{
    private sealed class InMemoryStore : IVisitorStatsStore
    {
        public VisitorStatsState? State { get; set; }

        public bool FailSaves { get; set; }

        public int SaveCount { get; private set; }

        public VisitorStatsState? Load() => State;

        public bool Save(VisitorStatsState state)
        {
            SaveCount++;

            if (FailSaves)
                return false;

            State = state;
            return true;
        }
    }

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

    [Fact]
    public void Counter_RestoresTodaysCountersFromTheSavedSnapshot()
    {
        var store = new InMemoryStore
        {
            State = new VisitorStatsState(
                "2024-05-01",
                5,
                new[] { "visitor-a", "visitor-b" },
                new[] { "visitor-a", "visitor-b", "visitor-from-yesterday" })
        };

        var stats = new VisitorCounter(NewClock(), store).GetStats();

        Assert.Equal(5, stats.PageViewsToday);
        Assert.Equal(2, stats.VisitorsToday);
        Assert.Equal(3, stats.TotalVisitors);
        // Nobody has been seen since this process started.
        Assert.Equal(0, stats.VisitorsOnline);
    }

    [Fact]
    public void Counter_StartsTheDayFromZero_WhenTheSnapshotIsFromAnEarlierDay()
    {
        var store = new InMemoryStore
        {
            State = new VisitorStatsState(
                "2024-04-30",
                40,
                new[] { "visitor-a" },
                new[] { "visitor-a", "visitor-b" })
        };

        var stats = new VisitorCounter(NewClock(), store).GetStats();

        Assert.Equal(0, stats.PageViewsToday);
        Assert.Equal(0, stats.VisitorsToday);
        // The lifetime total still recognises yesterday's visitors.
        Assert.Equal(2, stats.TotalVisitors);
    }

    [Fact]
    public void Counter_SavesTodayCountersSoTheySurviveARestart()
    {
        var store = new InMemoryStore();
        var counter = new VisitorCounter(NewClock(), store);

        counter.RecordVisit("visitor-a");
        counter.RecordVisit("visitor-a");
        counter.RecordVisit("visitor-b");
        counter.Dispose();

        var saved = store.State;

        Assert.NotNull(saved);
        Assert.Equal("2024-05-01", saved!.Day);
        Assert.Equal(3, saved.PageViewsToday);
        Assert.Equal(2, saved.TodayVisitorIds.Length);
        Assert.Contains("visitor-a", saved.TodayVisitorIds);
        Assert.Contains("visitor-b", saved.TodayVisitorIds);
        Assert.Equal(2, saved.AllVisitorIds.Length);
    }

    [Fact]
    public void Counter_ThrottlesWritesToTheStore()
    {
        var clock = NewClock();
        var store = new InMemoryStore();
        var counter = new VisitorCounter(clock, store);

        counter.RecordVisit("visitor-a");
        Assert.Equal(0, store.SaveCount);

        clock.Advance(TimeSpan.FromSeconds(6));
        counter.RecordVisit("visitor-b");

        Assert.Equal(1, store.SaveCount);
    }

    [Fact]
    public void Counter_KeepsCountingWhenTheStoreRefusesToSave()
    {
        var clock = NewClock();
        var store = new InMemoryStore { FailSaves = true };
        var counter = new VisitorCounter(clock, store);

        counter.RecordVisit("visitor-a");
        clock.Advance(TimeSpan.FromSeconds(6));
        counter.RecordVisit("visitor-b");
        clock.Advance(TimeSpan.FromSeconds(6));
        counter.RecordVisit("visitor-c");

        // Counting carries on, and every save is retried instead of being dropped.
        Assert.Equal(3, counter.GetStats().VisitorsToday);
        Assert.Equal(2, store.SaveCount);
    }

    [Fact]
    public void FileVisitorStatsStore_RoundTripsTheSnapshot()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tv-visitor-stats-{Guid.NewGuid():N}.json");

        try
        {
            var store = new FileVisitorStatsStore(path, NullLogger<FileVisitorStatsStore>.Instance);
            Assert.Null(store.Load());

            Assert.True(store.Save(new VisitorStatsState(
                "2024-05-01",
                7,
                new[] { "visitor-a" },
                new[] { "visitor-a", "visitor-b" })));

            var restored = store.Load();

            Assert.NotNull(restored);
            Assert.Equal("2024-05-01", restored!.Day);
            Assert.Equal(7, restored.PageViewsToday);
            Assert.Equal(new[] { "visitor-a" }, restored.TodayVisitorIds);
            Assert.Equal(2, restored.AllVisitorIds.Length);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
    }

    [Fact]
    public void FileVisitorStatsStore_RoundTripsTheDailyHistory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tv-visitor-stats-{Guid.NewGuid():N}.json");

        try
        {
            var store = new FileVisitorStatsStore(path, NullLogger<FileVisitorStatsStore>.Instance);

            Assert.True(store.Save(new VisitorStatsState(
                "2024-05-01",
                7,
                new[] { "visitor-a" },
                new[] { "visitor-a", "visitor-b" })
            {
                DailyHistory = new[]
                {
                    new DailyHistoryEntry("2024-04-29", 12, 4),
                    new DailyHistoryEntry("2024-04-30", 3, 1)
                }
            }));

            var restored = store.Load();

            Assert.NotNull(restored);
            Assert.Equal(2, restored!.DailyHistory.Length);
            Assert.Equal("2024-04-29", restored.DailyHistory[0].Day);
            Assert.Equal(12, restored.DailyHistory[0].PageViews);
            Assert.Equal(4, restored.DailyHistory[0].UniqueVisitors);
            Assert.Equal("2024-04-30", restored.DailyHistory[1].Day);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
    }

    [Fact]
    public void FileVisitorStatsStore_ReadsSnapshotsWrittenBeforeTheHistoryExisted()
    {
        var path = Path.Combine(Path.GetTempPath(), $"tv-visitor-stats-{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(path, """{"day":"2024-05-01","pageViewsToday":13,"todayVisitorIds":["a"],"allVisitorIds":["a"]}""");

            var store = new FileVisitorStatsStore(path, NullLogger<FileVisitorStatsStore>.Instance);
            var restored = store.Load();

            Assert.NotNull(restored);
            Assert.Equal(13, restored!.PageViewsToday);
            Assert.Empty(restored.DailyHistory);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void RollOver_KeepsTheFinishedDayInTheHistory()
    {
        var clock = NewClock();
        var counter = new VisitorCounter(clock);

        counter.RecordVisit("visitor-a");
        counter.RecordVisit("visitor-a");
        counter.RecordVisit("visitor-b");

        clock.Advance(TimeSpan.FromDays(1));
        counter.RecordVisit("visitor-c");

        var stats = counter.GetStats();

        // The day that ended keeps its numbers, so "yesterday" is still answerable.
        Assert.Equal(2, stats.VisitorsYesterday);
        Assert.Equal(3, stats.PageViewsYesterday);
        Assert.Single(stats.DailyHistory);
        Assert.Equal("2024-05-01", stats.DailyHistory[0].Day);
        Assert.Equal(3, stats.DailyHistory[0].PageViews);
        Assert.Equal(2, stats.DailyHistory[0].UniqueVisitors);
    }

    [Fact]
    public void Yesterday_IsZeroWhenTheDayIsNotKnown()
    {
        var counter = new VisitorCounter(NewClock());

        counter.RecordVisit("visitor-a");

        var stats = counter.GetStats();

        Assert.Equal(0, stats.VisitorsYesterday);
        Assert.Equal(0, stats.PageViewsYesterday);
    }

    [Fact]
    public void Restore_KeepsTheSnapshotDayAnswerableAsYesterday()
    {
        var store = new InMemoryStore
        {
            State = new VisitorStatsState(
                "2024-04-30",
                40,
                new[] { "visitor-a", "visitor-b" },
                new[] { "visitor-a", "visitor-b" })
        };

        var stats = new VisitorCounter(NewClock(), store).GetStats();

        // Today's counters start from zero, but the finished day is remembered.
        Assert.Equal(0, stats.PageViewsToday);
        Assert.Equal(0, stats.VisitorsToday);
        Assert.Equal(2, stats.VisitorsYesterday);
        Assert.Equal(40, stats.PageViewsYesterday);
        Assert.Single(stats.DailyHistory);
        Assert.Equal("2024-04-30", stats.DailyHistory[0].Day);
    }

    [Fact]
    public void Restore_KeepsTheStoredDailyHistory()
    {
        var store = new InMemoryStore
        {
            State = new VisitorStatsState(
                "2024-05-01",
                5,
                new[] { "visitor-a" },
                new[] { "visitor-a" })
            {
                DailyHistory = new[] { new DailyHistoryEntry("2024-04-30", 9, 3) }
            }
        };

        var stats = new VisitorCounter(NewClock(), store).GetStats();

        Assert.Single(stats.DailyHistory);
        Assert.Equal("2024-04-30", stats.DailyHistory[0].Day);
        Assert.Equal(3, stats.DailyHistory[0].UniqueVisitors);
    }

    [Fact]
    public void Counter_PersistsTheDailyHistoryAcrossARestart()
    {
        var store = new InMemoryStore();
        var clock = NewClock();
        var counter = new VisitorCounter(clock, store);

        counter.RecordVisit("visitor-a");
        clock.Advance(TimeSpan.FromDays(1));
        counter.RecordVisit("visitor-b");
        counter.Dispose();

        Assert.NotNull(store.State);
        Assert.Single(store.State!.DailyHistory);
        Assert.Equal("2024-05-01", store.State.DailyHistory[0].Day);

        // A restart on the next day still reports the finished day.
        var restored = new VisitorCounter(clock, store).GetStats();

        Assert.Equal(1, restored.VisitorsYesterday);
        Assert.Equal(1, restored.PageViewsYesterday);
    }

    [Fact]
    public void Counter_KeepsOnlyTheMostRecentDaysOfHistory()
    {
        var clock = NewClock();
        var counter = new VisitorCounter(clock);

        for (var day = 0; day < 40; day++)
        {
            counter.RecordVisit($"visitor-{day}");
            clock.Advance(TimeSpan.FromDays(1));
        }

        var stats = counter.GetStats();

        Assert.Equal(30, stats.DailyHistory.Count);
        Assert.Equal("2024-06-09", stats.DailyHistory[^1].Day);
        // The oldest days are dropped, the newest are kept.
        Assert.Equal("2024-05-11", stats.DailyHistory[0].Day);
    }
}
