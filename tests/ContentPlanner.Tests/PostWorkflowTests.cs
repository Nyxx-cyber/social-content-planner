using ContentPlanner.Web.Models;
using ContentPlanner.Web.Services;

namespace ContentPlanner.Tests;

public class PostWorkflowTests
{
    [Theory]
    [InlineData(PostStatus.Draft, PostAction.Submit, PostStatus.InReview)]
    [InlineData(PostStatus.InReview, PostAction.Approve, PostStatus.Approved)]
    [InlineData(PostStatus.InReview, PostAction.RequestChanges, PostStatus.ChangesRequested)]
    [InlineData(PostStatus.ChangesRequested, PostAction.Submit, PostStatus.InReview)]
    [InlineData(PostStatus.Approved, PostAction.MarkPublished, PostStatus.Published)]
    [InlineData(PostStatus.Approved, PostAction.Reopen, PostStatus.Draft)]
    [InlineData(PostStatus.InReview, PostAction.Reopen, PostStatus.Draft)]
    public void Allowed_moves_reach_the_expected_status(PostStatus from, PostAction action, PostStatus expected)
    {
        Assert.True(PostWorkflow.CanApply(from, action));
        Assert.Equal(expected, PostWorkflow.Apply(from, action));
    }

    [Theory]
    [InlineData(PostStatus.Draft, PostAction.MarkPublished)]      // can't skip approval
    [InlineData(PostStatus.Draft, PostAction.Approve)]            // client hasn't seen it
    [InlineData(PostStatus.ChangesRequested, PostAction.Approve)] // must be resubmitted first
    [InlineData(PostStatus.Published, PostAction.Reopen)]         // published is final
    [InlineData(PostStatus.Approved, PostAction.Submit)]
    public void Invalid_moves_are_rejected(PostStatus from, PostAction action)
    {
        Assert.False(PostWorkflow.CanApply(from, action));
        Assert.Throws<InvalidOperationException>(() => PostWorkflow.Apply(from, action));
    }

    [Fact]
    public void Published_posts_offer_no_actions()
    {
        Assert.Empty(PostWorkflow.AgencyActions(PostStatus.Published));
    }

    [Fact]
    public void Agency_never_gets_the_request_changes_button()
    {
        foreach (var status in Enum.GetValues<PostStatus>())
            Assert.DoesNotContain(PostAction.RequestChanges, PostWorkflow.AgencyActions(status));
    }

    [Theory]
    [InlineData(PostStatus.Approved, PostStatus.Draft)]                     // needs re-approval
    [InlineData(PostStatus.Draft, PostStatus.Draft)]
    [InlineData(PostStatus.InReview, PostStatus.InReview)]
    [InlineData(PostStatus.ChangesRequested, PostStatus.ChangesRequested)]  // editing is the fix
    public void Editing_an_approved_post_sends_it_back_to_draft(PostStatus before, PostStatus after)
    {
        Assert.Equal(after, PostWorkflow.AfterContentEdit(before));
    }
}
