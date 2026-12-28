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
        Assert.Contains("Submitted → In progress", page.Find(".timeline li.StatusChanged").TextContent);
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

    [Fact]
    public void OrderDetailsPage_Timeline_MilestoneThreeLinesHaveTheirIconsAndDetails()
    {
        // Arrange: a measurement and an invoice, each with its line in the history (milestone 3)
        var now = DateTimeOffset.Now;
        var order = TestDtos.NewOrder() with
        {
            History =
            [
                new("MeasurementRecorded", now.AddMinutes(-1), "Kari N.", "Brystvidde: 92 cm"),
                new("InvoiceSent", now, "Kari N.", "1001-1")
            ]
        };

        // Act
        var page = RenderOrder(order);

        // Assert
        var measurement = page.Find(".timeline li.MeasurementRecorded");
        Assert.Equal("📐", measurement.QuerySelector(".icon")!.TextContent);
        Assert.Contains("Brystvidde: 92 cm", measurement.TextContent);
        var invoice = page.Find(".timeline li.InvoiceSent");
        Assert.Equal("📨", invoice.QuerySelector(".icon")!.TextContent);
        Assert.Contains("1001-1", invoice.TextContent);
    }

    [Fact]
    public void OrderDetailsPage_FrontDeskRowAboveTheTimeline_SendsAnSmsAndHasNoNotes()
    {
        // Arrange: Kari at the counter (notes are for the workshop)
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder();
        var page = RenderOrder(order);

        // Act
        Assert.DoesNotContain(page.FindAll("form.note select.kind option"), o => o.GetAttribute("value") == "Note");
        page.Find("form.note select.kind").Change("SMS");
        page.Find("form.note input").Change(Examples.MessageContent);
        page.Find("form.note").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains((order.Id, "SMS", Examples.MessageContent), _orders.SentMessages));
    }

    [Fact]
    public void OrderDetailsPage_Timeline_ShowsTheKindAndTheStatusesInWords()
    {
        // Arrange
        var order = TestDtos.NewOrder() with
        {
            History = [new("StatusChanged", DateTimeOffset.Now, "Ola N.", null, null, "Submitted", "InProgress")]
        };

        // Act
        var page = RenderOrder(order);

        // Assert: words for the employees, not the names in the code
        var entry = page.Find(".timeline li.StatusChanged");
        Assert.Equal("Status changed", entry.QuerySelector(".what")!.TextContent);
        Assert.Contains("Submitted → In progress", entry.TextContent);
    }

    [Fact]
    public void OrderDetailsPage_TimerInTheHistory_ShowsAClockWithTheProduct()
    {
        // Arrange
        var order = TestDtos.NewOrder() with
        {
            History = [new("TimerStarted", DateTimeOffset.Now, "Ola N.", "Tailoring work, per hour")]
        };

        // Act
        var page = RenderOrder(order);

        // Assert
        var entry = page.Find(".timeline li.TimerStarted");
        Assert.Equal("⏱", entry.QuerySelector(".icon")!.TextContent);
        Assert.Contains("Tailoring work, per hour", entry.TextContent);
    }

    [Fact]
    public void OrderDetailsPage_TimelineAtTheSameTime_ShowsTheLastAddedFirst()
    {
        // Arrange: the order was created and started in the same moment, as in the demo
        var now = DateTimeOffset.Now;
        var order = TestDtos.NewOrder() with
        {
            History =
            [
                new("OrderCreated", now, "Kari N.", null),
                new("StatusChanged", now, "Ola N.", null, null, "Submitted", "InProgress")
            ]
        };

        // Act
        var page = RenderOrder(order);

        // Assert: newest first, also when the times are the same
        var entries = page.FindAll(".timeline li.entry");
        Assert.Contains("StatusChanged", entries[0].ClassName);
        Assert.Contains("OrderCreated", entries[1].ClassName);
    }
}
