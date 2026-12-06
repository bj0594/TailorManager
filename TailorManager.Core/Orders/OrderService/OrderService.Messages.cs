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
        if (channel == CommunicationChannel.InPerson)
        {
            throw new ArgumentException("Send an SMS or an email. What the customer says in the shop is recorded as a communication.");
        }
        Queue(order, channel, CommunicationSource.Manual, content, employee);
        return Save(order);
    }

    // The automated message when the order enters a status the customer must know about (§4): an SMS, and an email
    // when the customer has an email address (it is optional, milestone 3).
    private void QueueToCustomer(Order order, Func<Customer, string> text, User employee)
    {
        var customer = CustomerOf(order);
        var content = text(customer);
        Queue(order, CommunicationChannel.SMS, CommunicationSource.Automated, content, employee);
        if (!string.IsNullOrWhiteSpace(customer.Email))
        {
            Queue(order, CommunicationChannel.Email, CommunicationSource.Automated, content, employee);
        }
    }

    // A queued outgoing message to the customer, with a history line that points to it. The caller saves the order.
    // An email gets the order's subject ("Ordre 1001"), unless it has its own, like an invoice.
    // A customer without an email address gets no email (milestone 3), so SendMessage and SendInvoice fail before anything is queued.
    private void Queue(Order order, CommunicationChannel channel, CommunicationSource source, string content, User employee, string? subject = null)
    {
        var customer = CustomerOf(order);
        if (channel == CommunicationChannel.Email && string.IsNullOrWhiteSpace(customer.Email))
        {
            throw new ArgumentException("The customer has no email address.");
        }
        var message = new CommunicationEntry
        {
            Id = Guid.NewGuid(),
            Channel = channel,
            Direction = CommunicationDirection.Outgoing,
            Source = source,
            Content = content,
            Outcome = CommunicationOutcome.Queued,
            OccurredAt = _clock.GetUtcNow(),
            Address = channel == CommunicationChannel.SMS ? customer.Phone : customer.Email,
            Subject = channel == CommunicationChannel.Email ? subject ?? MessageTexts.Subject(order) : null
        };
        order.Communications.Add(message);
        AddHistory(order, employee, ActivityType.CommunicationRecorded, relatedEntityId: message.Id);
    }

    private Customer CustomerOf(Order order) =>
        _customerRepository.GetById(order.CustomerId) ?? throw new CustomerNotFoundException(order.CustomerId);
}
