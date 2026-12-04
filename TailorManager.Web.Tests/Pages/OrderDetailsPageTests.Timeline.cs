using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// The timeline on the order page (§5, The timeline). RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_Timeline_ShowsTheNoteTheMessageAndTheStatusChange()
    {
        // Arrange: a note, an SMS from the customer, and a status change, each with its line in the history
        var now = DateTimeOffset.Now;
        var reply = new CommunicationDto(Guid.NewGuid(), "SMS", "Incoming", "Customer", Examples.ReplyContent, "Received", now);
        var order = TestDtos.NewOrder() with
        {
            Communications = [reply],
            History =
            [
                new("StatusChanged", now.AddMinutes(-2), "Ola N.", null, null, "Submitted", "InProgress"),
                new("WorkNoteAdded", now.AddMinutes(-1), "Ola N.", Examples.WorkNote),
                new("CommunicationRecorded", now, null, null, reply.Id)
            ]
        };

        // Act
        var page = RenderOrder(order);

        // Assert
        Assert.Contains("Submitted → InProgress", page.Find(".timeline li.StatusChanged").TextContent);
        Assert.Contains(Examples.WorkNote, page.Find(".timeline li.WorkNoteAdded").TextContent);
        var message = page.Find(".timeline li.CommunicationRecorded").TextContent;
        Assert.Contains("SMS", message);
        Assert.Contains(Examples.ReplyContent, message);
        Assert.Contains("Received", message);
    }

    [Fact]
    public void OrderDetailsPage_Timeline_PendingRequestAndOpenFittingHaveTheirButtons()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer" };
        order = order.WithRequest(TestDtos.NewDecisionRequest()).WithFitting(TestDtos.NewFitting());

        // Act
        var page = RenderOrder(order);

        // Assert
        var request = page.Find(".timeline li.CustomerDecisionRequested");
        Assert.NotNull(request.QuerySelector("button.approve"));
        Assert.NotNull(request.QuerySelector("button.reject"));
        Assert.NotNull(page.Find(".timeline li.FittingScheduled").QuerySelector("button.completefitting"));
    }

    [Theory]
    [InlineData("SMS")]
    [InlineData("Email")]
    public void OrderDetailsPage_RowAboveTheTimeline_SendsAMessageToTheCustomer(string channel)
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };
        var page = RenderOrder(order);

        // Act: choose SMS or Email instead of a note
        page.Find("form.note select.kind").Change(channel);
        page.Find("form.note input").Change(Examples.MessageContent);
        page.Find("form.note").Submit();

        // Assert: sent, and in the timeline as queued
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, channel, Examples.MessageContent), _orders.SentMessages);
            Assert.Contains("Queued", page.Find(".timeline li.CommunicationRecorded").TextContent);
        });
    }
}
