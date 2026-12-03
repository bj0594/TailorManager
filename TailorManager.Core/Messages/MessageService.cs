using TailorManager.Core.Repository;

namespace TailorManager.Core;

// Sends the queued messages, and records what the providers tell us: the delivery status and the customer's replies (§4, milestone 2).
// OrderService only queues a message, so an order action never waits for a provider.
public class MessageService
{
    private readonly IOrderRepository _orders;
    private readonly ICustomerRepository _customers;
    private readonly IUserRepository _users;
    private readonly INotificationRepository _notifications;
    private readonly ISmsSender _sms;
    private readonly IEmailSender _email;
    private readonly TimeProvider _clock;

    public MessageService(IOrderRepository orders, ICustomerRepository customers, IUserRepository users, INotificationRepository notifications,
        ISmsSender sms, IEmailSender email, TimeProvider? clock = null)
    {
        _orders = orders;
        _customers = customers;
        _users = users;
        _notifications = notifications;
        _sms = sms;
        _email = email;
        _clock = clock ?? TimeProvider.System;
    }

    // Every queued message, through the SMS or the email provider. Returns how many were sent.
    public async Task<int> SendQueuedAsync()
    {
        var sent = 0;
        foreach (var order in _orders.GetWithQueuedMessages())
        {
            foreach (var message in order.Communications.Where(c => c.Outcome == CommunicationOutcome.Queued).ToList())
            {
                try
                {
                    message.ProviderMessageId = message.Channel == CommunicationChannel.SMS
                        ? await _sms.SendAsync(message.Address!, message.Content)
                        : await _email.SendAsync(message.Address!, message.Subject ?? MessageTexts.Subject(order), message.Content, message.Id);
                    message.Outcome = CommunicationOutcome.Sent;
                    sent++;
                }
                catch (MessageNotSentException)
                {
                    // The status of the order stays the same (§4). The timeline shows the failure.
                    message.Outcome = CommunicationOutcome.Failed;
                    AddHistory(order, ActivityType.CommunicationFailed, message.Id);
                }
            }
            _orders.Update(order);
        }
        return sent;
    }

    // The provider tells us the message arrived (Delivered) or not (Failed). Failed is shown in the timeline,
    // and the status of the order stays the same (§4).
    public void UpdateDeliveryStatus(string providerMessageId, CommunicationOutcome outcome)
    {
        // A status for a message we do not have (sent from another system on the same account): nothing to do.
        var order = _orders.FindByProviderMessageId(providerMessageId);
        if (order is null)
        {
            return;
        }
        var message = order.Communications.Single(c => c.ProviderMessageId == providerMessageId);
        message.Outcome = outcome;
        if (outcome == CommunicationOutcome.Failed)
        {
            AddHistory(order, ActivityType.CommunicationFailed, message.Id);
        }
        _orders.Update(order);
    }

    // An SMS from the customer (§4): matched by the phone number to the customer's only order that is not Delivered,
    // or else to the order with the latest SMS to that number.
    public Order? RecordIncomingSms(string fromPhone, string content, string providerMessageId, DateTimeOffset receivedAt)
    {
        if (AlreadyRecorded(providerMessageId))
        {
            return null;
        }
        var orders = _customers.FindByPhone(fromPhone)
            .SelectMany(customer => _orders.GetAll(new OrderFilter(CustomerId: customer.Id)))
            .ToList();
        var notDelivered = orders.Where(o => o.Status != OrderStatus.Delivered).ToList();
        var order = notDelivered.Count == 1 ? notDelivered[0] : LatestSmsTo(orders, fromPhone);

        // A number we do not know, or one with several orders and no SMS from us: the reply matches no order (§4).
        return order is null ? null : RecordReply(order, CommunicationChannel.SMS, fromPhone, content, providerMessageId, receivedAt);
    }

    // An email from the customer (§4): in the order of the message it replies to (the id in the reply address).
    public Order? RecordIncomingEmail(Guid repliedToMessageId, string fromAddress, string content, string providerMessageId, DateTimeOffset receivedAt)
    {
        if (AlreadyRecorded(providerMessageId))
        {
            return null;
        }
        var order = _orders.FindByMessageId(repliedToMessageId);
        return order is null ? null : RecordReply(order, CommunicationChannel.Email, fromAddress, content, providerMessageId, receivedAt);
    }

    // The order with the latest SMS we sent to the number, or null when none was sent to it.
    private static Order? LatestSmsTo(List<Order> orders, string phone) => orders
        .SelectMany(o => o.Communications
            .Where(c => c.Channel == CommunicationChannel.SMS && c.Direction == CommunicationDirection.Outgoing
                     && PhoneNumber.Digits(c.Address ?? "") == PhoneNumber.Digits(phone))
            .Select(c => (Order: o, c.OccurredAt)))
        .OrderByDescending(sent => sent.OccurredAt)
        .Select(sent => sent.Order)
        .FirstOrDefault();

    // The same reply is only recorded once: the provider sends it again when it did not get our answer (§4).
    private bool AlreadyRecorded(string providerMessageId) => _orders.FindByProviderMessageId(providerMessageId) is not null;

    // The customer's reply as an incoming message in the order, with a line in the history.
    // An employee records the decision from it: the reply never approves a change by itself (§4).
    private Order RecordReply(Order order, CommunicationChannel channel, string from, string content, string providerMessageId, DateTimeOffset receivedAt)
    {
        var reply = new CommunicationEntry
        {
            Id = Guid.NewGuid(),
            Channel = channel,
            Direction = CommunicationDirection.Incoming,
            Source = CommunicationSource.Customer,
            Content = content,
            Outcome = CommunicationOutcome.Received,
            OccurredAt = receivedAt.ToUniversalTime(),
            Address = from,
            ProviderMessageId = providerMessageId
        };
        order.Communications.Add(reply);
        AddHistory(order, ActivityType.CommunicationRecorded, reply.Id);
        _orders.Update(order);
        // The employee who has the order is told, or every Workshop employee when nobody has it (§4).
        if (order.AssignedEmployeeId is { } employeeId)
        {
            Notify(employeeId, order);
        }
        else
        {
            foreach (var employee in _users.GetByRole(Roles.Workshop))
            {
                Notify(employee.Id, order);
            }
        }
        return order;
    }

    // A CustomerReplied notification to the employee (§4).
    private void Notify(Guid employeeId, Order order) =>
        _notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Type = NotificationType.CustomerReplied,
            CreatedAt = _clock.GetUtcNow()
        });

    // A line in the history that no employee did: the provider told us, so there is no actor.
    private void AddHistory(Order order, ActivityType type, Guid relatedEntityId) =>
        order.History.Add(new OrderHistoryEntry
        {
            Id = Guid.NewGuid(),
            Type = type,
            RelatedEntityId = relatedEntityId,
            OccurredAt = _clock.GetUtcNow()
        });
}
