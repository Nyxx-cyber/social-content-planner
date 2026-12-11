using System.ComponentModel.DataAnnotations;

namespace ContentPlanner.Web.Models;

/// <summary>One planned social media post for a client.</summary>
public class Post
{
    public int Id { get; set; }

    public int ClientId { get; set; }
    public Client? Client { get; set; }

    [Required]
    public Platform Platform { get; set; } = Platform.Instagram;

    [Required, StringLength(120)]
    public string Title { get; set; } = "";

    [Required, StringLength(63_206)]
    public string Caption { get; set; } = "";

    /// <summary>Space-separated hashtags, stored without validation of the # sign.</summary>
    [StringLength(500)]
    public string? Hashtags { get; set; }

    /// <summary>What the image or video should show, for the designer.</summary>
    [StringLength(1000), Display(Name = "Visual brief")]
    public string? VisualBrief { get; set; }

    /// <summary>Planned publish time, in the agency's local time (SAST).</summary>
    [Display(Name = "Scheduled for")]
    public DateTime ScheduledFor { get; set; }

    public PostStatus Status { get; set; } = PostStatus.Draft;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public List<PostComment> Comments { get; set; } = [];

    /// <summary>Caption plus hashtags, the text that actually gets posted.</summary>
    public string FullText =>
        string.IsNullOrWhiteSpace(Hashtags) ? Caption : $"{Caption}\n\n{Hashtags}";
}

/// <summary>Feedback on a post, from the agency or the client.</summary>
public class PostComment
{
    public int Id { get; set; }

    public int PostId { get; set; }
    public Post? Post { get; set; }

    public CommentAuthor Author { get; set; }

    [Required, StringLength(2000)]
    public string Text { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
