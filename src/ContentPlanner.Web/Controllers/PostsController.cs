using System.Text;
using ContentPlanner.Web.Data;
using ContentPlanner.Web.Models;
using ContentPlanner.Web.Services;
using ContentPlanner.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ContentPlanner.Web.Controllers;

public class PostsController(AppDbContext db, TimeProvider clock) : Controller
{
    public async Task<IActionResult> Index(int? clientId, PostStatus? status, Platform? platform)
    {
        var query = db.Posts.AsNoTracking().Include(p => p.Client).AsQueryable();
        if (clientId is not null) query = query.Where(p => p.ClientId == clientId);
        if (status is not null) query = query.Where(p => p.Status == status);
        if (platform is not null) query = query.Where(p => p.Platform == platform);

        var posts = await query.OrderBy(p => p.ScheduledFor).ToListAsync();
        return View(new PostListViewModel(posts, await ClientOptions(clientId), clientId, status, platform));
    }

    public async Task<IActionResult> Details(int id)
    {
        var post = await db.Posts.AsNoTracking()
            .Include(p => p.Client)
            .Include(p => p.Comments.OrderBy(c => c.CreatedAt))
            .FirstOrDefaultAsync(p => p.Id == id);
        if (post is null) return NotFound();
        return View(new PostDetailsViewModel(post, PostWorkflow.AgencyActions(post.Status), ReviewLinks.For(Request, post.Client!)));
    }

    /// <summary>New post form. The calendar's "+" passes the client and the day clicked.</summary>
    public async Task<IActionResult> Create(int? clientId, DateOnly? date)
    {
        var day = date ?? DateOnly.FromDateTime(clock.GetLocalNow().DateTime.AddDays(1));
        var input = new PostInput { ClientId = clientId, ScheduledFor = day.ToDateTime(new TimeOnly(9, 0)) };
        return View("Form", new PostFormViewModel(input, await ClientOptions(clientId), null, null));
    }

    [HttpPost]
    public async Task<IActionResult> Create(PostInput input)
    {
        await CheckClientExists(input);
        if (!ModelState.IsValid)
            return View("Form", new PostFormViewModel(input, await ClientOptions(input.ClientId), null, null));

        var post = new Post();
        input.ApplyTo(post);
        db.Posts.Add(post);
        await db.SaveChangesAsync();
        TempData["Flash"] = "Post created as a draft.";
        return RedirectToAction(nameof(Details), new { id = post.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var post = await db.Posts.FindAsync(id);
        if (post is null) return NotFound();
        return View("Form", new PostFormViewModel(PostInput.From(post), await ClientOptions(post.ClientId), id, post.Status));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, PostInput input)
    {
        var post = await db.Posts.FindAsync(id);
        if (post is null) return NotFound();
        await CheckClientExists(input);
        if (!ModelState.IsValid)
            return View("Form", new PostFormViewModel(input, await ClientOptions(input.ClientId), id, post.Status));

        var before = post.Status;
        if (input.ApplyTo(post)) post.Status = PostWorkflow.AfterContentEdit(post.Status);
        post.UpdatedAt = clock.GetLocalNow().DateTime;
        await db.SaveChangesAsync();

        TempData["Flash"] = before == PostStatus.Approved && post.Status == PostStatus.Draft
            ? "Saved. The content changed, so this post is back to draft and needs approving again."
            : "Post saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Moves a post through the workflow (send for review, mark published, and so on).</summary>
    [HttpPost]
    public async Task<IActionResult> Transition(int id, PostAction action)
    {
        var post = await db.Posts.FindAsync(id);
        if (post is null) return NotFound();
        if (!PostWorkflow.CanApply(post.Status, action) || action == PostAction.RequestChanges)
        {
            TempData["Flash"] = $"That isn't possible while the post is {StatusInfo.Label(post.Status).ToLowerInvariant()}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        post.Status = PostWorkflow.Apply(post.Status, action);
        post.UpdatedAt = clock.GetLocalNow().DateTime;
        await db.SaveChangesAsync();
        TempData["Flash"] = $"{StatusInfo.Label(post.Status)}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Comment(int id, string text)
    {
        var post = await db.Posts.FindAsync(id);
        if (post is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(text))
        {
            db.PostComments.Add(new PostComment
            {
                PostId = id, Author = CommentAuthor.Agency,
                Text = text.Trim()[..Math.Min(text.Trim().Length, 2000)],
                CreatedAt = clock.GetLocalNow().DateTime,
            });
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Copies a post to another platform as a new draft, a common agency shortcut.</summary>
    [HttpPost]
    public async Task<IActionResult> Duplicate(int id, Platform platform)
    {
        var post = await db.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (post is null) return NotFound();
        var copy = new Post
        {
            ClientId = post.ClientId, Platform = platform, Title = post.Title, Caption = post.Caption,
            Hashtags = post.Hashtags, VisualBrief = post.VisualBrief, ScheduledFor = post.ScheduledFor,
        };
        db.Posts.Add(copy);
        await db.SaveChangesAsync();
        TempData["Flash"] = $"Copied to {platform} as a new draft. Check the caption fits.";
        return RedirectToAction(nameof(Edit), new { id = copy.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var post = await db.Posts.FindAsync(id);
        if (post is null) return NotFound();
        db.Posts.Remove(post);
        await db.SaveChangesAsync();
        TempData["Flash"] = "Post deleted.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Downloads one client's plan for a month as CSV.</summary>
    public async Task<IActionResult> Export(int clientId, int year, int month)
    {
        if (month is < 1 or > 12 || year is < 2000 or > 2100) return BadRequest();
        var client = await db.Clients.FindAsync(clientId);
        if (client is null) return NotFound();

        var start = new DateTime(year, month, 1);
        var posts = await db.Posts.AsNoTracking()
            .Where(p => p.ClientId == clientId && p.ScheduledFor >= start && p.ScheduledFor < start.AddMonths(1))
            .ToListAsync();

        // UTF-8 with a BOM so Excel shows accents and emoji correctly.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(CsvExporter.Export(posts))).ToArray();
        var safeName = string.Concat(client.Name.Where(char.IsLetterOrDigit));
        return File(bytes, "text/csv", $"{safeName}-{year}-{month:00}.csv");
    }

    private async Task CheckClientExists(PostInput input)
    {
        if (input.ClientId is not null && !await db.Clients.AnyAsync(c => c.Id == input.ClientId))
            ModelState.AddModelError(nameof(PostInput.ClientId), "Choose a client.");
    }

    private async Task<IEnumerable<SelectListItem>> ClientOptions(int? selected) =>
        (await db.Clients.AsNoTracking().OrderBy(c => c.Name).ToListAsync())
        .Select(c => new SelectListItem(c.Name, c.Id.ToString(), c.Id == selected));
}
