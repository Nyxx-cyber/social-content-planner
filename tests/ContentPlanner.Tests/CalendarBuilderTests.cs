using ContentPlanner.Web.Models;
using ContentPlanner.Web.Services;

namespace ContentPlanner.Tests;

public class CalendarBuilderTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    [Fact]
    public void Weeks_start_on_monday_and_have_seven_days()
    {
        var view = CalendarBuilder.Build(2026, 12, [], Today);
        Assert.All(view.Weeks, w =>
        {
            Assert.Equal(7, w.Count);
            Assert.Equal(DayOfWeek.Monday, w[0].Date.DayOfWeek);
        });
    }

    [Fact]
    public void December_2026_grid_runs_from_30_november_to_3_january()
    {
        // 1 Dec 2026 is a Tuesday and 31 Dec a Thursday.
        var view = CalendarBuilder.Build(2026, 12, [], Today);
        Assert.Equal(new DateOnly(2026, 11, 30), view.Weeks[0][0].Date);
        Assert.Equal(new DateOnly(2027, 1, 3), view.Weeks[^1][^1].Date);
        Assert.Equal(5, view.Weeks.Count);
        Assert.False(view.Weeks[0][0].InMonth);
    }

    [Fact]
    public void A_month_starting_on_monday_has_no_leading_padding()
    {
        var view = CalendarBuilder.Build(2027, 2, [], Today); // 1 Feb 2027 is a Monday
        Assert.Equal(new DateOnly(2027, 2, 1), view.Weeks[0][0].Date);
        Assert.Equal(4, view.Weeks.Count); // 28 days, Monday to Sunday: exactly four rows
    }

    [Fact]
    public void Posts_land_on_their_day_sorted_by_time_and_today_is_marked()
    {
        var late = new Post { Title = "Late", ScheduledFor = new DateTime(2026, 12, 11, 18, 0, 0) };
        var early = new Post { Title = "Early", ScheduledFor = new DateTime(2026, 12, 11, 8, 30, 0) };
        var view = CalendarBuilder.Build(2026, 12, [late, early], Today);

        var day = view.Weeks.SelectMany(w => w).Single(d => d.Date == Today);
        Assert.True(day.IsToday);
        Assert.Equal(["Early", "Late"], day.Posts.Select(p => p.Title));
        Assert.Equal(2, view.Weeks.SelectMany(w => w).Sum(d => d.Posts.Count));
    }

    [Fact]
    public void Previous_and_next_wrap_around_the_year()
    {
        Assert.Equal((2026, 12), CalendarBuilder.Build(2027, 1, [], Today).Previous);
        Assert.Equal((2027, 1), CalendarBuilder.Build(2026, 12, [], Today).Next);
        Assert.Equal("December 2026", CalendarBuilder.Build(2026, 12, [], Today).Title);
    }
}
