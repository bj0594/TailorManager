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

    [Fact]
    public async Task SendQueuedAsync_ProviderRefuses_MarksItFailedWithAHistoryEntry()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        _app.Orders.SendMessage(order.Id, CommunicationChannel.SMS, Examples.MessageContent, _app.Employee);
        _app.SmsSender.Refuse = true;

        // Act
        var sent = await _service.SendQueuedAsync();

        // Assert
        Assert.Equal(0, sent);
        var stored = _app.Orders.GetOrder(order.Id);
        var message = Assert.Single(stored.Communications);
        Assert.Equal(CommunicationOutcome.Failed, message.Outcome);
        Assert.Single(stored.History, h => h.Type == ActivityType.CommunicationFailed && h.RelatedEntityId == message.Id);
        Assert.Equal(OrderStatus.InProgress, stored.Status);
    }

    [Theory]
    [InlineData(CommunicationOutcome.Delivered, 0)]
    [InlineData(CommunicationOutcome.Failed, 1)]
    public async Task UpdateDeliveryStatus_KnownProviderId_SetsTheOutcome(CommunicationOutcome outcome, int failedEntries)
    {
        // Arrange: a sent SMS, with the id the fake provider gave it
        var order = _app.AddOrderInProgress();
        _app.Orders.SendMessage(order.Id, CommunicationChannel.SMS, Examples.MessageContent, _app.Employee);
        await _service.SendQueuedAsync();
        var providerId = Assert.Single(_app.Orders.GetOrder(order.Id).Communications).ProviderMessageId!;

        // Act
        _service.UpdateDeliveryStatus(providerId, outcome);

        // Assert
        var stored = _app.Orders.GetOrder(order.Id);
        Assert.Equal(outcome, Assert.Single(stored.Communications).Outcome);
        Assert.Equal(failedEntries, stored.History.Count(h => h.Type == ActivityType.CommunicationFailed));
    }

    [Fact]
    public async Task UpdateDeliveryStatus_UnknownProviderId_ChangesNothing()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        _app.Orders.SendMessage(order.Id, CommunicationChannel.SMS, Examples.MessageContent, _app.Employee);
        await _service.SendQueuedAsync();

        // Act
        _service.UpdateDeliveryStatus("SM-UNKNOWN", CommunicationOutcome.Failed);

        // Assert
        var stored = _app.Orders.GetOrder(order.Id);
        Assert.Equal(CommunicationOutcome.Sent, Assert.Single(stored.Communications).Outcome);
        Assert.DoesNotContain(stored.History, h => h.Type == ActivityType.CommunicationFailed);
    }

    [Fact]
    public void RecordIncomingSms_OneOrderNotDelivered_RecordsTheReplyThere()
    {
        // Arrange: Anna has a delivered order (free, so it can be delivered without a payment) and one in progress
        var customer = _app.AddCustomer();
        var delivered = _app.AddOrder(customer.Id, agreedPrice: 0m);
        _app.Orders.StartOrder(delivered.Id, _app.Employee);
        _app.Orders.MarkReadyForPickup(delivered.Id, _app.Employee);
        _app.Orders.MarkDelivered(delivered.Id, _app.Employee);
        var open = _app.AddOrder(customer.Id, Examples.OtherWorkDescription);

        // Act: the number as Twilio sends it, with +47
        var result = _service.RecordIncomingSms("+4798765432", Examples.ReplyContent, Examples.SmsProviderId, _app.Clock.Now);

        // Assert
        Assert.Equal(open.Id, result!.Id);
        var reply = _app.Orders.GetOrder(open.Id).Communications.Single(c => c.Direction == CommunicationDirection.Incoming);
        Assert.Equal(Examples.ReplyContent, reply.Content);
    }

    [Fact]
    public void RecordIncomingSms_TwoOrdersNotDelivered_RecordsTheReplyWhereTheLatestSmsWent()
    {
        // Arrange: an SMS on each order, the second an hour later
        var customer = _app.AddCustomer();
        var first = _app.AddOrder(customer.Id);
        var second = _app.AddOrder(customer.Id, Examples.OtherWorkDescription);
        _app.Orders.SendMessage(first.Id, CommunicationChannel.SMS, Examples.MessageContent, _app.Employee);
        _app.Clock.Advance(TimeSpan.FromHours(1));
        _app.Orders.SendMessage(second.Id, CommunicationChannel.SMS, Examples.MessageContent, _app.Employee);

        // Act
        var result = _service.RecordIncomingSms(Examples.ReplyPhone, Examples.ReplyContent, Examples.SmsProviderId, _app.Clock.Now);

        // Assert
        Assert.Equal(second.Id, result!.Id);
    }

    [Fact]
    public void RecordIncomingSms_AssignedOrder_RecordsTheReplyAndNotifiesTheAssignedEmployee()
    {
        // Arrange: Employee started the order, so it is theirs
        var order = _app.AddOrderInProgress();

        // Act
        _service.RecordIncomingSms(Examples.ReplyPhone, Examples.ReplyContent, Examples.SmsProviderId, _app.Clock.Now);

        // Assert
        var stored = _app.Orders.GetOrder(order.Id);
        var reply = Assert.Single(stored.Communications);
        Assert.Equal(CommunicationDirection.Incoming, reply.Direction);
        Assert.Equal(CommunicationSource.Customer, reply.Source);
        Assert.Equal(CommunicationOutcome.Received, reply.Outcome);
        Assert.Equal(Examples.SmsProviderId, reply.ProviderMessageId);
        Assert.Single(stored.History, h => h.Type == ActivityType.CommunicationRecorded && h.RelatedEntityId == reply.Id);
        var notification = Assert.Single(_app.NotificationRepository.GetForEmployee(_app.Employee.Id));
        Assert.Equal(NotificationType.CustomerReplied, notification.Type);
        Assert.Equal(order.Id, notification.OrderId);
    }

    [Fact]
    public void RecordIncomingSms_NobodyHasTheOrder_NotifiesEveryWorkshopEmployee()
    {
        // Arrange: two Workshop employees, and an order nobody has started. Employee is FrontDesk.
        var ola = TestData.NewEmployee(Roles.Workshop);
        var per = TestData.NewEmployee(Roles.Workshop);
        _app.UserRepository.Add(ola);
        _app.UserRepository.Add(per);
        _app.AddOrder();

        // Act
        _service.RecordIncomingSms(Examples.ReplyPhone, Examples.ReplyContent, Examples.SmsProviderId, _app.Clock.Now);

        // Assert
        Assert.Single(_app.NotificationRepository.GetForEmployee(ola.Id));
        Assert.Single(_app.NotificationRepository.GetForEmployee(per.Id));
        Assert.Empty(_app.NotificationRepository.GetForEmployee(_app.Employee.Id));
    }

    [Fact]
    public void RecordIncomingEmail_ReplyToAMessage_RecordsItInThatOrderWithANotification()
    {
        // Arrange: an email from the order. Its id is in the reply address.
        var order = _app.AddOrderInProgress();
        var sent = _app.Orders.SendMessage(order.Id, CommunicationChannel.Email, Examples.MessageContent, _app.Employee);
        var messageId = Assert.Single(sent.Communications).Id;

        // Act
        var result = _service.RecordIncomingEmail(messageId, Examples.CustomerEmail, Examples.ReplyContent, Examples.EmailProviderId, _app.Clock.Now);

        // Assert
        Assert.Equal(order.Id, result!.Id);
        var reply = _app.Orders.GetOrder(order.Id).Communications.Single(c => c.Direction == CommunicationDirection.Incoming);
        Assert.Equal(CommunicationChannel.Email, reply.Channel);
        Assert.Equal(Examples.ReplyContent, reply.Content);
        Assert.Equal(NotificationType.CustomerReplied, Assert.Single(_app.NotificationRepository.GetForEmployee(_app.Employee.Id)).Type);
    }

    [Fact]
    public void RecordIncomingSms_SameProviderIdTwice_RecordsItOnce()
    {
        // Arrange: Twilio tried again, because it did not get our answer the first time
        var order = _app.AddOrderInProgress();
        _service.RecordIncomingSms(Examples.ReplyPhone, Examples.ReplyContent, Examples.SmsProviderId, _app.Clock.Now);

        // Act
        var result = _service.RecordIncomingSms(Examples.ReplyPhone, Examples.ReplyContent, Examples.SmsProviderId, _app.Clock.Now);

        // Assert
        Assert.Null(result);
        Assert.Single(_app.Orders.GetOrder(order.Id).Communications);
        Assert.Single(_app.NotificationRepository.GetForEmployee(_app.Employee.Id));
    }

    [Fact]
    public void RecordIncomingEmail_SameProviderIdTwice_RecordsItOnce()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var messageId = Assert.Single(_app.Orders.SendMessage(order.Id, CommunicationChannel.Email, Examples.MessageContent, _app.Employee).Communications).Id;
        _service.RecordIncomingEmail(messageId, Examples.CustomerEmail, Examples.ReplyContent, Examples.EmailProviderId, _app.Clock.Now);

        // Act
        var result = _service.RecordIncomingEmail(messageId, Examples.CustomerEmail, Examples.ReplyContent, Examples.EmailProviderId, _app.Clock.Now);

        // Assert
        Assert.Null(result);
        Assert.Single(_app.Orders.GetOrder(order.Id).Communications, c => c.Direction == CommunicationDirection.Incoming);
    }

    [Fact]
    public void RecordIncomingSms_UnknownNumber_IsIgnored()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.RecordIncomingSms("+4711111111", Examples.ReplyContent, Examples.SmsProviderId, _app.Clock.Now);

        // Assert
        Assert.Null(result);
        Assert.Empty(_app.Orders.GetOrder(order.Id).Communications);
    }

    [Fact]
    public void RecordIncomingEmail_UnknownMessage_IsIgnored()
    {
        // Act: a reply address with an id that is no message of ours
        var result = _service.RecordIncomingEmail(Guid.NewGuid(), Examples.CustomerEmail, Examples.ReplyContent, Examples.EmailProviderId, _app.Clock.Now);

        // Assert
        Assert.Null(result);
        Assert.Empty(_app.NotificationRepository.GetForEmployee(_app.Employee.Id));
    }
}
