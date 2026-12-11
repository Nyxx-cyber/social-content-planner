using System.Globalization;
using ContentPlanner.Web.Models;

namespace ContentPlanner.Web.Services;

public record CalendarDay(DateOnly Date, bool InMonth, bool IsToday, IReadOnlyList<Post> Posts);

public record MonthView(int Year, int Month, IReadOnlyList<IReadOnlyList<CalendarDay>> Weeks)
{
    public string Title => new DateTime(Year, Month, 1).ToString("MMMM yyyy", CultureInfo.GetCultureInfo("en-ZA"));
    public (int Year, int Month) Previous => Month == 1 ? (Year - 1, 12) : (Year, Month - 1);
    public (int Year, int Month) Next => Month == 12 ? (Year + 1, 1) : (Year, Month + 1);
}

/// <summary>
/// Builds a month grid for the calendar view: whole weeks, Monday first (as in South Africa),
/// padded with days from the neighbouring months so every row has seven cells.
/// </summary>
public static class CalendarBuilder
{
    public static MonthView Build(int year, int month, IEnumerable<Post> posts, DateOnly today)
    {
        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);

        // DayOfWeek: Sunday = 0 … Saturday = 6. Shift so Monday = 0.
        int Offset(DateOnly d) => ((int)d.DayOfWeek + 6) % 7;
        var gridStart = first.AddDays(-Offset(first));
        var gridEnd = last.AddDays(6 - Offset(last));

        var byDay = posts
            .GroupBy(p => DateOnly.FromDateTime(p.ScheduledFor))
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Post>)g.OrderBy(p => p.ScheduledFor).ToList());

        var weeks = new List<IReadOnlyList<CalendarDay>>();
        for (var weekStart = gridStart; weekStart <= gridEnd; weekStart = weekStart.AddDays(7))
        {
            var week = Enumerable.Range(0, 7)
                .Select(i => weekStart.AddDays(i))
                .Select(d => new CalendarDay(
                    d,
                    InMonth: d.Month == month,
                    IsToday: d == today,
                    Posts: byDay.TryGetValue(d, out var list) ? list : []))
                .ToList();
            weeks.Add(week);
        }
        return new MonthView(year, month, weeks);
    }
}
