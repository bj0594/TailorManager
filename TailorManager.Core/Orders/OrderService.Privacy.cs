namespace TailorManager.Core;

// The customer's rights to their personal data (milestone 3, Personvern.md). They are here, and not in CustomerService,
// because they need the customer's orders too.
public partial class OrderService
{
    // The right of access: the customer and every order of theirs, with the history, the messages and the measurements.
    public CustomerExport ExportCustomer(Guid customerId)
    {
        var customer = _customerRepository.GetById(customerId) ?? throw new CustomerNotFoundException(customerId);
        var orders = _repository.GetAll(new OrderFilter(CustomerId: customerId));
        return new CustomerExport(customer, orders, _clock.GetUtcNow());
    }

    // The right to erasure, as far as the bookkeeping rules allow (Personvern.md): the name, the contact details,
    // the measurements, the signatures and the message texts are removed, and the amounts, the invoices and the payments
    // are kept. A queued message is not sent. Every order gets a history line, so it shows who did it and when.
    public Customer AnonymizeCustomer(Guid customerId, User employee)
    {
        var customer = _customerRepository.GetById(customerId) ?? throw new CustomerNotFoundException(customerId);
        var orders = _repository.GetAll(new OrderFilter(CustomerId: customerId));
        if (orders.Any(o => o.Status is not (OrderStatus.Delivered or OrderStatus.Cancelled)))
        {
            throw new InvalidOperationException("The customer has orders that are not delivered.");
        }

        customer.Name = "Anonymized customer";
        customer.Phone = "";
        customer.Email = "";
        customer.Address = "";
        _customerRepository.Update(customer);

        foreach (var order in orders)
        {
            Anonymize(order);
            AddHistory(order, employee, ActivityType.CustomerAnonymized);
            Save(order);
        }
        return customer;
    }

    // What on the order points to the customer. The work description, the lines, the amounts and the rest of the history stay.
    private static void Anonymize(Order order)
    {
        order.Measurements.Clear();
        order.Signatures.Clear();
        foreach (var message in order.Communications)
        {
            message.Content = "";
            message.Address = null;
            if (message.Outcome == CommunicationOutcome.Queued)
            {
                message.Outcome = CommunicationOutcome.Failed;
            }
        }
        // The measurement lines in the history have the value in the note ("Brystvidde: 92 cm").
        foreach (var entry in order.History.Where(h => h.Type == ActivityType.MeasurementRecorded))
        {
            entry.Note = null;
        }
    }
}
