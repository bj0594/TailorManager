namespace TailorManager.Core;

// The customer's rights to their personal data (milestone 3, Personvern.md). They are here, and not in CustomerService,
// because they need the customer's orders too.
public partial class OrderService
{
    public CustomerExport ExportCustomer(Guid customerId) => throw new NotImplementedException();
}
