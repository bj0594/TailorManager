using TailorManager.Core;

namespace TailorManager.Tests;

// MessageService with fake repositories and fake senders: sending the queued messages,
// the delivery status, and the customer's replies (§5, milestone 2).
public class MessageServiceTests
{
    private readonly FakeServices _app = new();
    private readonly MessageService _service;

    public MessageServiceTests()
    {
        _service = _app.Messages;
    }

    [Fact]
    public async Task SendQueuedAsync_QueuedSmsAndEmail_SendsThemAndMarksThemSent()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        _app.Orders.SendMessage(order.Id, CommunicationChannel.SMS, Examples.MessageContent, _app.Employee);
        _app.Orders.SendMessage(order.Id, CommunicationChannel.Email, Examples.MessageContent, _app.Employee);

        // Act
        var sent = await _service.SendQueuedAsync();

        // Assert
        Assert.Equal(2, sent);
        Assert.Equal(Examples.CustomerPhone, Assert.Single(_app.SmsSender.Sent).To);
        Assert.Equal(Examples.CustomerEmail, Assert.Single(_app.EmailSender.Sent).To);
        Assert.All(_app.Orders.GetOrder(order.Id).Communications, message =>
        {
            Assert.Equal(CommunicationOutcome.Sent, message.Outcome);
            Assert.NotNull(message.ProviderMessageId);
        });
    }
}
