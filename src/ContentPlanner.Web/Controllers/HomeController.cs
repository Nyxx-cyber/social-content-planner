using ContentPlanner.Web.Data;
using ContentPlanner.Web.Models;
using ContentPlanner.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContentPlanner.Web.Controllers;

public class HomeController(AppDbContext db, TimeProvider clock) : Controller
{
    /// <summary>Dashboard: what needs attention today.</summary>
    public async Task<IActionResult> Index()
    {
        var now = clock.GetLocalNow().DateTime;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var monthEnd = monthStart.AddMonths(1);

        var counts = await db.Posts
            .Where(p => p.ScheduledFor >= monthStart && p.ScheduledFor < monthEnd)
            .GroupBy(p => p.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        foreach (var s in Enum.GetValues<PostStatus>()) counts.TryAdd(s, 0);

        var withClient = db.Posts.Include(p => p.Client).AsNoTracking();
        var awaiting = await withClient.Where(p => p.Status == PostStatus.InReview).OrderBy(p => p.ScheduledFor).ToListAsync();
        var changes = await withClient.Where(p => p.Status == PostStatus.ChangesRequested).OrderBy(p => p.ScheduledFor).ToListAsync();
        var week = await withClient
            .Where(p => p.ScheduledFor >= now.Date && p.ScheduledFor < now.Date.AddDays(7))
            .OrderBy(p => p.ScheduledFor).ToListAsync();

        var clients = await db.Clients.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new
            {
                Client = c,
                Upcoming = c.Posts.Count(p => p.ScheduledFor >= now && p.Status != PostStatus.Published),
                Pending = c.Posts.Count(p => p.Status == PostStatus.InReview),
            })
            .ToListAsync();

        return View(new DashboardViewModel(
            counts, awaiting, changes, week,
            clients.Select(c => (c.Client, c.Upcoming, c.Pending)).ToList(),
            now));
    }

    public IActionResult Error() => View("Status", 500);

    [Route("Home/Status/{code:int}")]
    public IActionResult Status(int code) => View("Status", code);
}
