using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// CommunicationForm and CommunicationList on the order page. RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_RecordCommunication_ShowsTheMessage()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer" };
        var page = RenderOrder(order);

        // Act
        page.Find("form.communication select.channel").Change("Email");
        page.Find("form.communication select.direction").Change("Incoming");
        page.Find("form.communication input.content").Change(Examples.CommunicationContent);
        page.Find("form.communication").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            var (id, communication) = Assert.Single(_orders.RecordedCommunications);
            Assert.Equal(order.Id, id);
            Assert.Equal(("Email", "Incoming", "Customer", Examples.CommunicationContent, "Received"),
                (communication.Channel, communication.Direction, communication.Source, communication.Content, communication.Outcome));
            Assert.Contains(Examples.CommunicationContent, page.Find("ul.communications").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_FailedMessage_ShowsFailed()
    {
        // Arrange
        var failed = new CommunicationDto(Guid.NewGuid(), "SMS", "Outgoing", "Manual", Examples.CommunicationContent, "Failed", DateTimeOffset.Now);
        var order = TestDtos.NewOrder() with { Status = "InProgress", Communications = [failed] };

        // Act
        var page = RenderOrder(order);

        // Assert
        Assert.Contains("Failed", Assert.Single(page.FindAll("ul.communications li")).TextContent);
    }

    [Fact]
    public void OrderDetailsPage_Communications_AreShownInWords()
    {
        // Arrange: what the customer said at the counter
        var answer = new CommunicationDto(Guid.NewGuid(), "InPerson", "Incoming", "Customer", Examples.CommunicationContent, "Received", DateTimeOffset.Now);
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer", Communications = [answer] };

        // Act
        var page = RenderOrder(order);

        // Assert
        var line = Assert.Single(page.FindAll("ul.communications li")).TextContent;
        Assert.Contains("In person from the customer", line);
        Assert.DoesNotContain("InPerson", line);
    }

    [Fact]
    public void OrderDetailsPage_RecordCommunicationInPerson_SendsTheChannel()
    {
        // Arrange: Anna answers at the fitting
        _tokens.Role = Roles.Workshop;
        var order = TestDtos.NewOrder() with { Status = "WaitingForCustomer" };
        var page = RenderOrder(order);

        // Act: the channel is in the list
        Assert.Contains(page.FindAll("form.communication select.channel option"), o => o.GetAttribute("value") == "InPerson");
        page.Find("form.communication select.channel").Change("InPerson");
        page.Find("form.communication input.content").Change(Examples.CommunicationContent);
        page.Find("form.communication").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal("InPerson", Assert.Single(_orders.RecordedCommunications).Communication.Channel));
    }
}
