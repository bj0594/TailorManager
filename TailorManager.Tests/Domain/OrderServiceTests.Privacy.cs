using TailorManager.Core;

namespace TailorManager.Tests;

// The export and the anonymization of a customer (OrderService.Privacy.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void ExportCustomer_WithOrders_ReturnsTheCustomerAndOnlyTheirOrders()
    {
        // Arrange: Anna's order, and another customer's
        var customer = _app.AddCustomer();
        var order = _app.AddOrder(customer.Id);
        _app.AddOrder();

        // Act
        var export = _service.ExportCustomer(customer.Id);

        // Assert
        Assert.Equal(customer.Id, export.Customer.Id);
        Assert.Equal(order.Id, Assert.Single(export.Orders).Id);
        Assert.Equal(_app.Clock.GetUtcNow(), export.ExportedAt);
    }
}
