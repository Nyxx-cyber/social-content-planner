using ContentPlanner.Web.Models;

namespace ContentPlanner.Web.Services;

/// <summary>Things that can happen to a post.</summary>
public enum PostAction
{
    Submit,          // agency sends it to the client for review
    Approve,         // client approves (or agency records an approval given elsewhere, e.g. WhatsApp)
    RequestChanges,  // client asks for changes
    MarkPublished,   // agency confirms it went live
    Reopen,          // agency pulls it back to draft
}

/// <summary>
/// The approval workflow as a small state machine.
/// Every status change in the app goes through <see cref="Apply"/>, so an invalid move
/// (say, publishing a post the client never approved) is impossible, not just hidden in the UI.
///
///   Draft ──Submit──▶ InReview ──Approve──▶ Approved ──MarkPublished──▶ Published
///                        │  ▲                   │
///          RequestChanges│  │Submit             │Reopen
///                        ▼  │                   ▼
///                  ChangesRequested            Draft
/// </summary>
public static class PostWorkflow
{
    private static readonly Dictionary<(PostStatus From, PostAction Action), PostStatus> Moves = new()
    {
        [(PostStatus.Draft, PostAction.Submit)] = PostStatus.InReview,
        [(PostStatus.ChangesRequested, PostAction.Submit)] = PostStatus.InReview,
        [(PostStatus.InReview, PostAction.Approve)] = PostStatus.Approved,
        [(PostStatus.InReview, PostAction.RequestChanges)] = PostStatus.ChangesRequested,
        [(PostStatus.InReview, PostAction.Reopen)] = PostStatus.Draft,
        [(PostStatus.Approved, PostAction.MarkPublished)] = PostStatus.Published,
        [(PostStatus.Approved, PostAction.Reopen)] = PostStatus.Draft,
    };

    public static bool CanApply(PostStatus from, PostAction action) => Moves.ContainsKey((from, action));

    /// <summary>Returns the new status, or throws if the move isn't allowed.</summary>
    public static PostStatus Apply(PostStatus from, PostAction action) =>
        Moves.TryGetValue((from, action), out var to)
            ? to
            : throw new InvalidOperationException($"Can't {Label(action).ToLowerInvariant()} a post that is {StatusInfo.Label(from).ToLowerInvariant()}.");

    /// <summary>Actions the agency can take from a status, in the order buttons should appear.</summary>
    public static IReadOnlyList<PostAction> AgencyActions(PostStatus from) =>
        new[] { PostAction.Submit, PostAction.Approve, PostAction.MarkPublished, PostAction.Reopen }
            .Where(a => CanApply(from, a))
            .ToList();

    /// <summary>
    /// What happens to the status when the agency edits a post's content.
    /// An approved post that changes needs approving again; everything else keeps its status.
    /// </summary>
    public static PostStatus AfterContentEdit(PostStatus current) =>
        current == PostStatus.Approved ? PostStatus.Draft : current;

    public static string Label(PostAction action) => action switch
    {
        PostAction.Submit => "Send for review",
        PostAction.Approve => "Mark approved",
        PostAction.RequestChanges => "Request changes",
        PostAction.MarkPublished => "Mark published",
        PostAction.Reopen => "Back to draft",
        _ => action.ToString(),
    };
}
