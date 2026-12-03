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

    public Task<int> SendQueuedAsync() => throw new NotImplementedException();
}
