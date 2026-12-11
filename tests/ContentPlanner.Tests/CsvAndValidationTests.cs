using System.ComponentModel.DataAnnotations;
using ContentPlanner.Web.Models;
using ContentPlanner.Web.Services;
using ContentPlanner.Web.ViewModels;

namespace ContentPlanner.Tests;

public class CsvExporterTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("plain", "plain")]
    [InlineData("a, b", "\"a, b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("=HYPERLINK(\"x\")", "\"'=HYPERLINK(\"\"x\"\")\"")] // formula injection neutralised
    [InlineData("+27 78", "'+27 78")]
    public void Escape_quotes_and_neutralises_formulas(string? input, string expected)
    {
        Assert.Equal(expected, CsvExporter.Escape(input));
    }

    [Fact]
    public void Export_has_a_header_and_rows_in_date_order()
    {
        var csv = CsvExporter.Export(
        [
            new Post { Title = "Second", Caption = "b", Platform = Platform.X, ScheduledFor = new DateTime(2026, 12, 5, 9, 0, 0) },
            new Post { Title = "First", Caption = "a", Platform = Platform.Instagram, ScheduledFor = new DateTime(2026, 12, 1, 14, 30, 0), Status = PostStatus.InReview },
        ]);
        var lines = csv.TrimEnd().Split(Environment.NewLine);
        Assert.Equal(3, lines.Length);
        Assert.StartsWith("Date,Time,Platform", lines[0]);
        Assert.Equal("2026-12-01,14:30,Instagram,First,In review,a,,", lines[1]);
    }
}

public class PostInputValidationTests
{
    private static List<ValidationResult> Validate(PostInput input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return results;
    }

    private static PostInput Valid(Platform platform, string caption, string? tags = null) => new()
    {
        ClientId = 1, Platform = platform, Title = "Test", Caption = caption, Hashtags = tags,
        ScheduledFor = new DateTime(2026, 12, 12, 9, 0, 0),
    };

    [Fact]
    public void A_tweet_within_280_characters_is_valid()
    {
        Assert.Empty(Validate(Valid(Platform.X, new string('a', 280))));
    }

    [Fact]
    public void Hashtags_count_towards_the_platform_limit()
    {
        // 270 + 2 (blank line) + 9 = 281 > 280
        var results = Validate(Valid(Platform.X, new string('a', 270), "#tagtag12"));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(PostInput.Caption)));
    }

    [Fact]
    public void The_same_caption_fits_on_instagram()
    {
        Assert.Empty(Validate(Valid(Platform.Instagram, new string('a', 2_000))));
    }

    [Fact]
    public void Editing_content_is_detected_but_rescheduling_is_not()
    {
        var post = new Post { ClientId = 1, Platform = Platform.Instagram, Title = "Test", Caption = "Hello" };
        var input = PostInput.From(post);
        input.ScheduledFor = new DateTime(2026, 12, 20, 9, 0, 0);
        Assert.False(input.ApplyTo(post));   // moving the date alone doesn't need re-approval

        input.Caption = "Hello there";
        Assert.True(input.ApplyTo(post));
    }
}
