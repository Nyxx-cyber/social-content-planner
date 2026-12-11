using System.ComponentModel.DataAnnotations;
using ContentPlanner.Web.Models;
using ContentPlanner.Web.Services;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ContentPlanner.Web.ViewModels;

public record DashboardViewModel(
    IReadOnlyDictionary<PostStatus, int> CountsThisMonth,
    IReadOnlyList<Post> AwaitingClient,
    IReadOnlyList<Post> ChangesRequested,
    IReadOnlyList<Post> NextSevenDays,
    IReadOnlyList<(Client Client, int Upcoming, int Pending)> Clients,
    DateTime Now);

/// <summary>
/// What the post form is allowed to set. Binding to this instead of the Post entity stops a
/// crafted form from changing Status, timestamps or another client's data (over-posting).
/// </summary>
public class PostInput : IValidatableObject
{
    [Required, Display(Name = "Client")]
    public int? ClientId { get; set; }

    [Required]
    public Platform Platform { get; set; } = Platform.Instagram;

    [Required, StringLength(120)]
    public string Title { get; set; } = "";

    [Required]
    public string Caption { get; set; } = "";

    [StringLength(500)]
    public string? Hashtags { get; set; }

    [StringLength(1000), Display(Name = "Visual brief")]
    public string? VisualBrief { get; set; }

    [Required, Display(Name = "Scheduled for")]
    public DateTime ScheduledFor { get; set; }

    /// <summary>The platform's limit applies to the caption and hashtags together, as they're posted.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var length = Caption.Length + (string.IsNullOrWhiteSpace(Hashtags) ? 0 : Hashtags.Length + 2);
        var limit = PlatformInfo.CaptionLimit(Platform);
        if (length > limit)
            yield return new ValidationResult(
                $"{Platform} allows {limit:N0} characters including hashtags; this post has {length:N0}.",
                [nameof(Caption)]);
    }

    public static PostInput From(Post p) => new()
    {
        ClientId = p.ClientId, Platform = p.Platform, Title = p.Title, Caption = p.Caption,
        Hashtags = p.Hashtags, VisualBrief = p.VisualBrief, ScheduledFor = p.ScheduledFor,
    };

    /// <summary>Copies the editable fields onto an entity. Returns true if anything the client sees changed.</summary>
    public bool ApplyTo(Post p)
    {
        var contentChanged = p.Caption != Caption || p.Hashtags != Hashtags || p.Platform != Platform || p.Title != Title;
        p.ClientId = ClientId!.Value;
        p.Platform = Platform;
        p.Title = Title.Trim();
        p.Caption = Caption.Trim();
        p.Hashtags = string.IsNullOrWhiteSpace(Hashtags) ? null : Hashtags.Trim();
        p.VisualBrief = string.IsNullOrWhiteSpace(VisualBrief) ? null : VisualBrief.Trim();
        p.ScheduledFor = ScheduledFor;
        return contentChanged;
    }
}

public record PostFormViewModel(PostInput Input, IEnumerable<SelectListItem> Clients, int? PostId, PostStatus? Status);

public record PostListViewModel(
    IReadOnlyList<Post> Posts,
    IEnumerable<SelectListItem> Clients,
    int? ClientId,
    PostStatus? Status,
    Platform? Platform);

public record PostDetailsViewModel(Post Post, IReadOnlyList<PostAction> Actions, string ReviewUrl);

public record CalendarViewModel(MonthView Month, IEnumerable<SelectListItem> Clients, int? ClientId, Client? SelectedClient);

public record ClientDetailsViewModel(Client Client, IReadOnlyDictionary<PostStatus, int> Counts, IReadOnlyList<Post> Upcoming, string ReviewUrl);

public record ReviewViewModel(Client Client, IReadOnlyList<Post> Pending, IReadOnlyList<Post> RecentlyDecided, string? Message);
