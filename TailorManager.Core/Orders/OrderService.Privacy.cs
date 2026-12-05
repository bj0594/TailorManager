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

    public Customer AnonymizeCustomer(Guid customerId, User employee) => throw new NotImplementedException();
}
