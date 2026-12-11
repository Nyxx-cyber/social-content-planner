using ContentPlanner.Web.Data;
using ContentPlanner.Web.Services;
using ContentPlanner.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ContentPlanner.Web.Controllers;

public class CalendarController(AppDbContext db, TimeProvider clock) : Controller
{
    public async Task<IActionResult> Index(int? year, int? month, int? clientId)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var y = year ?? today.Year;
        var m = month is >= 1 and <= 12 ? month.Value : today.Month;
        if (y is < 2000 or > 2100) y = today.Year;

        // Load the whole visible grid (up to six days either side of the month).
        var from = new DateTime(y, m, 1).AddDays(-7);
        var to = new DateTime(y, m, 1).AddMonths(1).AddDays(7);
        var query = db.Posts.AsNoTracking().Include(p => p.Client)
            .Where(p => p.ScheduledFor >= from && p.ScheduledFor < to);
        if (clientId is not null) query = query.Where(p => p.ClientId == clientId);

        var monthView = CalendarBuilder.Build(y, m, await query.ToListAsync(), today);
        var clients = await db.Clients.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var options = clients.Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == clientId));

        return View(new CalendarViewModel(monthView, options, clientId, clients.FirstOrDefault(c => c.Id == clientId)));
    }
}
