namespace ContentPlanner.Web.Models;

/// <summary>Where a post will be published.</summary>
public enum Platform
{
    Instagram = 1,
    Facebook = 2,
    TikTok = 3,
    LinkedIn = 4,
    X = 5,
    YouTube = 6,
}

/// <summary>
/// The approval workflow a post moves through.
/// Allowed moves are defined in <see cref="ContentPlanner.Web.Services.PostWorkflow"/>.
/// </summary>
public enum PostStatus
{
    Draft = 1,
    InReview = 2,
    ChangesRequested = 3,
    Approved = 4,
    Published = 5,
}

/// <summary>Who wrote a comment on a post.</summary>
public enum CommentAuthor
{
    Agency = 1,
    Client = 2,
}

/// <summary>Display names and per-platform rules, kept in one place so views and validation agree.</summary>
public static class PlatformInfo
{
    /// <summary>
    /// Maximum caption length for each platform, in characters.
    /// TikTok uses 2,200: the limit its posting API enforces for scheduling tools.
    /// </summary>
    public static int CaptionLimit(Platform platform) => platform switch
    {
        Platform.X => 280,
        Platform.Instagram => 2_200,
        Platform.TikTok => 2_200,
        Platform.LinkedIn => 3_000,
        Platform.YouTube => 5_000,   // video description
        Platform.Facebook => 63_206,
        _ => 2_200,
    };

    /// <summary>Short CSS-friendly key used for colour coding in the UI.</summary>
    public static string CssKey(Platform platform) => platform.ToString().ToLowerInvariant();
}

public static class StatusInfo
{
    public static string Label(PostStatus status) => status switch
    {
        PostStatus.InReview => "In review",
        PostStatus.ChangesRequested => "Changes requested",
        _ => status.ToString(),
    };

    public static string CssKey(PostStatus status) => status switch
    {
        PostStatus.InReview => "review",
        PostStatus.ChangesRequested => "changes",
        _ => status.ToString().ToLowerInvariant(),
    };
}
