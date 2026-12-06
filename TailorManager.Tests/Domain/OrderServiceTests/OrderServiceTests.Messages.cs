using TailorManager.Core;

namespace TailorManager.Tests;

// SMS and email to the customer from the order (§5, milestone 2). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Theory]
    [InlineData(CommunicationChannel.SMS, Examples.CustomerPhone)]
    [InlineData(CommunicationChannel.Email, Examples.CustomerEmail)]
    public void SendMessage_ToTheCustomer_QueuesItToTheirPhoneOrEmail(CommunicationChannel channel, string address)
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.SendMessage(order.Id, channel, Examples.MessageContent, _app.Employee);

        // Assert
        var message = Assert.Single(result.Communications);
        Assert.Equal(address, message.Address);
        Assert.Equal(CommunicationDirection.Outgoing, message.Direction);
        Assert.Equal(CommunicationSource.Manual, message.Source);
        Assert.Equal(CommunicationOutcome.Queued, message.Outcome);
        Assert.Single(result.History, h => h.Type == ActivityType.CommunicationRecorded && h.RelatedEntityId == message.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SendMessage_EmptyContent_ThrowsAndQueuesNothing(string content)
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var exception = Assert.Throws<ArgumentException>(() => _service.SendMessage(order.Id, CommunicationChannel.SMS, content, _app.Employee));

        // Assert
        Assert.Equal("The message is required.", exception.Message);
        Assert.Empty(_service.GetOrder(order.Id).Communications);
    }

    [Fact]
    public void SendMessage_EmailToCustomerWithoutEmail_ThrowsAndQueuesNothing()
    {
        // Arrange
        var customer = _app.Customers.AddCustomer(Examples.CustomerName, Examples.CustomerPhone, "", "");
        var order = _app.AddOrder(customer.Id);

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.SendMessage(order.Id, CommunicationChannel.Email, Examples.MessageContent, _app.Employee));
        Assert.Equal("The customer has no email address.", error.Message);
        Assert.Empty(_service.GetOrder(order.Id).Communications);
    }

    [Fact]
    public void SendMessage_InPerson_ThrowsAndQueuesNothing()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act + Assert: what is said in the shop is recorded, never sent
        Assert.Throws<ArgumentException>(() => _service.SendMessage(order.Id, CommunicationChannel.InPerson, Examples.MessageContent, _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).Communications);
    }
}
