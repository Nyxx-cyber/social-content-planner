using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace ContentPlanner.Web.Models;

/// <summary>A business whose social media the agency manages.</summary>
public class Client
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(100), Display(Name = "Contact person")]
    public string? ContactName { get; set; }

    [EmailAddress, StringLength(200), Display(Name = "Contact email")]
    public string? ContactEmail { get; set; }

    /// <summary>Hex colour used to tell clients apart on the calendar.</summary>
    [Required, RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Use a hex colour like #165a46.")]
    [Display(Name = "Calendar colour")]
    public string Colour { get; set; } = "#165a46";

    /// <summary>
    /// Secret token in the client's review link (/review/{token}).
    /// 128 random bits, so the link can't be guessed; regenerate it to revoke old links.
    /// </summary>
    [Required, StringLength(64)]
    public string ReviewToken { get; set; } = NewToken();

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public List<Post> Posts { get; set; } = [];

    public static string NewToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
}
