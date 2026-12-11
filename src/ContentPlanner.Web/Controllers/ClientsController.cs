using ContentPlanner.Web.Data;
using ContentPlanner.Web.Models;
using ContentPlanner.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContentPlanner.Web.Controllers;

public class ClientsController(AppDbContext db, TimeProvider clock) : Controller
{
    public async Task<IActionResult> Index()
    {
        var clients = await db.Clients.AsNoTracking().Include(c => c.Posts).OrderBy(c => c.Name).ToListAsync();
        return View(clients);
    }

    public async Task<IActionResult> Details(int id)
    {
        var client = await db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (client is null) return NotFound();

        var now = clock.GetLocalNow().DateTime;
        var counts = await db.Posts.Where(p => p.ClientId == id)
            .GroupBy(p => p.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        foreach (var s in Enum.GetValues<PostStatus>()) counts.TryAdd(s, 0);

        var upcoming = await db.Posts.AsNoTracking()
            .Where(p => p.ClientId == id && p.ScheduledFor >= now.Date)
            .OrderBy(p => p.ScheduledFor).Take(10).ToListAsync();

        return View(new ClientDetailsViewModel(client, counts, upcoming, ReviewLinks.For(Request, client)));
    }

    public IActionResult Create() => View("Form", new Client());

    [HttpPost]
    public async Task<IActionResult> Create([Bind("Name,ContactName,ContactEmail,Colour")] Client client)
    {
        if (!ModelState.IsValid) return View("Form", client);
        client.Name = client.Name.Trim();
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        TempData["Flash"] = $"Added {client.Name}.";
        return RedirectToAction(nameof(Details), new { id = client.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var client = await db.Clients.FindAsync(id);
        return client is null ? NotFound() : View("Form", client);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, [Bind("Name,ContactName,ContactEmail,Colour")] Client input)
    {
        var client = await db.Clients.FindAsync(id);
        if (client is null) return NotFound();
        // ReviewToken isn't posted, so validate only the fields the form owns.
        ModelState.Remove(nameof(Client.ReviewToken));
        if (!ModelState.IsValid) { input.Id = id; return View("Form", input); }

        client.Name = input.Name.Trim();
        client.ContactName = input.ContactName;
        client.ContactEmail = input.ContactEmail;
        client.Colour = input.Colour;
        await db.SaveChangesAsync();
        TempData["Flash"] = "Client updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Issues a new review link. The old one stops working immediately.</summary>
    [HttpPost]
    public async Task<IActionResult> NewReviewLink(int id)
    {
        var client = await db.Clients.FindAsync(id);
        if (client is null) return NotFound();
        client.ReviewToken = Client.NewToken();
        await db.SaveChangesAsync();
        TempData["Flash"] = "New review link created. The old link no longer works.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var client = await db.Clients.FindAsync(id);
        if (client is null) return NotFound();
        db.Clients.Remove(client);   // posts and comments cascade
        await db.SaveChangesAsync();
        TempData["Flash"] = $"Deleted {client.Name} and their posts.";
        return RedirectToAction(nameof(Index));
    }
}

/// <summary>Builds the absolute URL a client opens to review their posts.</summary>
public static class ReviewLinks
{
    public static string For(HttpRequest request, Client client) =>
        $"{request.Scheme}://{request.Host}{request.PathBase}/review/{client.ReviewToken}";
}
