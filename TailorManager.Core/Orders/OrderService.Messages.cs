namespace TailorManager.Core;

// SMS and email to the customer, sent from the order (milestone 2). A message is queued here,
// and MessageService sends it afterwards, so an order action never fails because a provider is down.
public partial class OrderService
{
    // A message written by the employee, to the customer's phone number or email address.
    public Order SendMessage(Guid id, CommunicationChannel channel, string content, User employee)
    {
        var order = GetOrder(id);
        RequireText(content, "The message is required.");
        var customer = _customerRepository.GetById(order.CustomerId) ?? throw new CustomerNotFoundException(order.CustomerId);
        var message = new CommunicationEntry
        {
            Id = Guid.NewGuid(),
            Channel = channel,
            Direction = CommunicationDirection.Outgoing,
            Source = CommunicationSource.Manual,
            Content = content,
            Outcome = CommunicationOutcome.Queued,
            OccurredAt = _clock.GetUtcNow(),
            Address = channel == CommunicationChannel.SMS ? customer.Phone : customer.Email
        };
        order.Communications.Add(message);
        AddHistory(order, employee, ActivityType.CommunicationRecorded, relatedEntityId: message.Id);
        return Save(order);
    }
}
