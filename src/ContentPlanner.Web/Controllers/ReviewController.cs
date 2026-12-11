using ContentPlanner.Web.Data;
using ContentPlanner.Web.Models;
using ContentPlanner.Web.Services;
using ContentPlanner.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ContentPlanner.Web.Controllers;

/// <summary>
/// The client-facing approval page, reached through a secret link: /review/{token}.
/// The client sees only their own posts that are waiting for review and can approve them or ask
/// for changes. No login needed, so it works for a busy manager on a phone.
/// </summary>
public class ReviewController(AppDbContext db, TimeProvider clock) : Controller
{
    public async Task<IActionResult> Index(string token)
    {
        var client = await FindClient(token);
        if (client is null) return NotFound();

        var since = clock.GetLocalNow().DateTime.AddDays(-14);
        var pending = await db.Posts.AsNoTracking()
            .Where(p => p.ClientId == client.Id && p.Status == PostStatus.InReview)
            .OrderBy(p => p.ScheduledFor).ToListAsync();
        var decided = await db.Posts.AsNoTracking()
            .Where(p => p.ClientId == client.Id && p.UpdatedAt >= since &&
                        (p.Status == PostStatus.Approved || p.Status == PostStatus.ChangesRequested))
            .OrderByDescending(p => p.UpdatedAt).Take(10).ToListAsync();

        return View(new ReviewViewModel(client, pending, decided, TempData["Flash"] as string));
    }

    [HttpPost]
    public async Task<IActionResult> Approve(string token, int id)
    {
        var (client, post) = await FindPendingPost(token, id);
        if (client is null) return NotFound();
        if (post is null) return Stale(token);

        post.Status = PostWorkflow.Apply(post.Status, PostAction.Approve);
        post.UpdatedAt = clock.GetLocalNow().DateTime;
        await db.SaveChangesAsync();
        TempData["Flash"] = $"Thanks! \"{post.Title}\" is approved.";
        return RedirectToAction(nameof(Index), new { token });
    }

    [HttpPost]
    public async Task<IActionResult> RequestChanges(string token, int id, string? comment)
    {
        var (client, post) = await FindPendingPost(token, id);
        if (client is null) return NotFound();
        if (post is null) return Stale(token);
        if (string.IsNullOrWhiteSpace(comment))
        {
            TempData["Flash"] = "Please tell us what you'd like changed.";
            return RedirectToAction(nameof(Index), new { token });
        }

        var now = clock.GetLocalNow().DateTime;
        post.Status = PostWorkflow.Apply(post.Status, PostAction.RequestChanges);
        post.UpdatedAt = now;
        var text = comment.Trim();
        post.Comments.Add(new PostComment { Author = CommentAuthor.Client, Text = text[..Math.Min(text.Length, 2000)], CreatedAt = now });
        await db.SaveChangesAsync();
        TempData["Flash"] = $"Got it. We'll update \"{post.Title}\" and send it back to you.";
        return RedirectToAction(nameof(Index), new { token });
    }

    private Task<Client?> FindClient(string token) =>
        string.IsNullOrWhiteSpace(token) || token.Length > 64
            ? Task.FromResult<Client?>(null)
            : db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.ReviewToken == token);

    /// <summary>
    /// Finds a post only if it belongs to this link's client and is still in review, so one
    /// client's link can never touch another client's posts.
    /// </summary>
    private async Task<(Client? Client, Post? Post)> FindPendingPost(string token, int id)
    {
        var client = await FindClient(token);
        if (client is null) return (null, null);
        var post = await db.Posts.FirstOrDefaultAsync(p => p.Id == id && p.ClientId == client.Id && p.Status == PostStatus.InReview);
        return (client, post);
    }

    private IActionResult Stale(string token)
    {
        TempData["Flash"] = "That post has already been dealt with.";
        return RedirectToAction(nameof(Index), new { token });
    }
}
