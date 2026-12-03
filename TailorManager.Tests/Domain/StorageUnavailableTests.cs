using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// The services do not catch storage errors: the API turns them into 503 (§6).
public class StorageUnavailableTests
{
    [Fact]
    public void FindCustomers_StorageUnavailable_LetsTheErrorThrough()
    {
        // Arrange
        var service = new CustomerService(new BrokenCustomerRepository());

        // Act + Assert
        Assert.Throws<BrokenStorageException>(() => service.FindCustomers(Examples.CustomerName));
    }

    [Fact]
    public void ListOrders_StorageUnavailable_LetsTheErrorThrough()
    {
        // Arrange
        var service = new OrderService(new BrokenOrderRepository(), new BrokenCustomerRepository(), new FakeProductRepository(), new FakeNotificationRepository());

        // Act + Assert
        Assert.Throws<BrokenStorageException>(() => service.ListOrders());
    }
}
