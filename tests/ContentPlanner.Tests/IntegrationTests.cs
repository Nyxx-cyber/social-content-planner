using System.Net;
using ContentPlanner.Web.Models;
using ContentPlanner.Web.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace ContentPlanner.Tests;

/// <summary>End-to-end tests: real routing, controllers, views, EF Core and SQLite.</summary>
public class IntegrationTests : IClassFixture<AppFactory>
{
    private readonly AppFactory _app;
    private readonly HttpClient _http;

    public IntegrationTests(AppFactory app)
    {
        _app = app;
        _http = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    private Client ClientNamed(string prefix) => _app.WithDb(db => db.Clients.AsNoTracking().Single(c => c.Name.StartsWith(prefix)));

    private Post PostWhere(Func<Post, bool> match) =>
        _app.WithDb(db => db.Posts.AsNoTracking().Include(p => p.Comments).AsEnumerable().First(match));

    private PostStatus StatusOf(int id) => _app.WithDb(db => db.Posts.AsNoTracking().Single(p => p.Id == id).Status);

    [Theory]
    [InlineData("/")]
    [InlineData("/Calendar")]
    [InlineData("/Calendar?year=2027&month=2")]
    [InlineData("/Posts")]
    [InlineData("/Posts?status=InReview")]
    [InlineData("/Posts/Create")]
    [InlineData("/Clients")]
    [InlineData("/Clients/Create")]
    public async Task Main_pages_load(string url)
    {
        var response = await _http.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Content Planner", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_review_link_is_404()
    {
        var response = await _http.GetAsync("/review/0000000000000000");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Review_page_shows_only_that_clients_pending_posts()
    {
        var gym = ClientNamed("Ironbark");
        var html = await _http.GetStringAsync($"/review/{gym.ReviewToken}");
        Assert.Contains("New member special", html);      // Ironbark, in review
        Assert.DoesNotContain("Sunday lunch bookings", html); // the bistro's post
    }

    [Fact]
    public async Task Client_can_approve_through_their_link()
    {
        var florist = ClientNamed("Willow");
        var post = PostWhere(p => p.ClientId == florist.Id && p.Status == PostStatus.InReview);
        var url = $"/review/{florist.ReviewToken}";

        var token = await _http.GetFormTokenAsync(url);
        var response = await _http.PostFormAsync($"{url}/Approve/{post.Id}", token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(PostStatus.Approved, StatusOf(post.Id));
    }

    [Fact]
    public async Task A_link_cannot_approve_another_clients_post()
    {
        var bistro = ClientNamed("Harbour");
        var gymPost = PostWhere(p => p.Title == "New member special");
        var url = $"/review/{bistro.ReviewToken}";

        // The token belongs to this browser session, not to one form, so any page's form will do.
        var token = await _http.GetFormTokenAsync("/Posts/Create");
        await _http.PostFormAsync($"{url}/Approve/{gymPost.Id}", token);

        Assert.Equal(PostStatus.InReview, StatusOf(gymPost.Id));
    }

    [Fact]
    public async Task Requesting_changes_needs_a_comment_and_saves_it()
    {
        var bistro = ClientNamed("Harbour");
        var post = PostWhere(p => p.ClientId == bistro.Id && p.Status == PostStatus.InReview);
        var url = $"/review/{bistro.ReviewToken}";
        var token = await _http.GetFormTokenAsync(url);

        await _http.PostFormAsync($"{url}/RequestChanges/{post.Id}", token, ("comment", "   "));
        Assert.Equal(PostStatus.InReview, StatusOf(post.Id));

        await _http.PostFormAsync($"{url}/RequestChanges/{post.Id}", token, ("comment", "Please add the price: R295 per person."));
        var updated = PostWhere(p => p.Id == post.Id);
        Assert.Equal(PostStatus.ChangesRequested, updated.Status);
        Assert.Contains(updated.Comments, c => c.Author == CommentAuthor.Client && c.Text.Contains("R295"));
    }

    [Fact]
    public async Task Posts_without_the_anti_forgery_token_are_rejected()
    {
        var gym = ClientNamed("Ironbark");
        var post = PostWhere(p => p.Title == "New member special");
        var response = await _http.PostAsync($"/review/{gym.ReviewToken}/Approve/{post.Id}", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(PostStatus.InReview, StatusOf(post.Id));
    }

    [Fact]
    public async Task A_draft_cannot_jump_straight_to_published()
    {
        var draft = PostWhere(p => p.Status == PostStatus.Draft);
        var token = await _http.GetFormTokenAsync($"/Posts/Details/{draft.Id}");
        await _http.PostFormAsync($"/Posts/Transition/{draft.Id}", token, ("action", nameof(PostAction.MarkPublished)));
        Assert.Equal(PostStatus.Draft, StatusOf(draft.Id));
    }

    [Fact]
    public async Task Creating_a_post_over_the_platform_limit_shows_an_error_and_saves_nothing()
    {
        var gym = ClientNamed("Ironbark");
        var before = _app.WithDb(db => db.Posts.Count());
        var token = await _http.GetFormTokenAsync("/Posts/Create");

        var response = await _http.PostFormAsync("/Posts/Create", token,
            ("ClientId", gym.Id.ToString()), ("Platform", "X"), ("Title", "Too long"),
            ("Caption", new string('a', 300)), ("ScheduledFor", "2026-12-20T09:00"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // form shown again
        Assert.Contains("X allows 280 characters", await response.Content.ReadAsStringAsync());
        Assert.Equal(before, _app.WithDb(db => db.Posts.Count()));
    }

    [Fact]
    public async Task Creating_a_valid_post_saves_a_draft()
    {
        var gym = ClientNamed("Ironbark");
        var token = await _http.GetFormTokenAsync("/Posts/Create");
        var response = await _http.PostFormAsync("/Posts/Create", token,
            ("ClientId", gym.Id.ToString()), ("Platform", "Instagram"), ("Title", "Integration test post"),
            ("Caption", "Hello from the tests"), ("Hashtags", "#test"), ("ScheduledFor", "2026-12-21T07:30"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var saved = PostWhere(p => p.Title == "Integration test post");
        Assert.Equal(PostStatus.Draft, saved.Status);
        Assert.Equal(new DateTime(2026, 12, 21, 7, 30, 0), saved.ScheduledFor);
    }

    [Fact]
    public async Task Changing_an_approved_post_sends_it_back_to_draft()
    {
        var approved = PostWhere(p => p.Status == PostStatus.Approved && p.Title == "Deadlift form check");
        var token = await _http.GetFormTokenAsync($"/Posts/Edit/{approved.Id}");
        await _http.PostFormAsync($"/Posts/Edit/{approved.Id}", token,
            ("ClientId", approved.ClientId.ToString()), ("Platform", approved.Platform.ToString()),
            ("Title", approved.Title), ("Caption", approved.Caption + " Updated."),
            ("Hashtags", approved.Hashtags ?? ""), ("ScheduledFor", approved.ScheduledFor.ToString("yyyy-MM-ddTHH:mm")));
        Assert.Equal(PostStatus.Draft, StatusOf(approved.Id));
    }

    [Fact]
    public async Task Csv_export_downloads_the_month()
    {
        var bistro = ClientNamed("Harbour");
        var month = PostWhere(p => p.ClientId == bistro.Id).ScheduledFor;
        var response = await _http.GetAsync($"/Posts/Export?clientId={bistro.Id}&year={month.Year}&month={month.Month}");

        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]); // UTF-8 BOM for Excel
        Assert.Contains("Date,Time,Platform", System.Text.Encoding.UTF8.GetString(bytes));
    }
}
