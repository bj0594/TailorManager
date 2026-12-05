using Microsoft.EntityFrameworkCore;
using TailorManager.Core;
using TailorManager.Core.Repository;
using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// The order contract tests against PostgreSQL, and what only the database does.
public class EfOrderRepositoryTests : OrderRepositoryContractTests, IClassFixture<EfDatabaseFixture>
{
    private readonly EfDatabaseFixture _db;

    public EfOrderRepositoryTests(EfDatabaseFixture db) => _db = db;

    protected override IOrderRepository CreateRepository() => new EfOrderRepository(_db.CreateContext());

    protected override IOrderRepository Reopen(IOrderRepository repository) => CreateRepository();

    [Fact]
    public void Add_TransactionAlreadyRegistered_ThrowsDbUpdateException()
    {
        // Arrange: two orders with the same transaction, like two employees registering the same terminal payment at once.
        // OrderService checks HasPayment first, but only the database can stop two at the same time.
        var reference = $"TX-{Guid.NewGuid()}";
        var first = TestData.NewOrder();
        first.Payments.Add(new Payment { Id = Guid.NewGuid(), Amount = Examples.PaymentAmount, TransactionReference = reference });
        CreateRepository().Add(first);
        var second = TestData.NewOrder();
        second.Payments.Add(new Payment { Id = Guid.NewGuid(), Amount = Examples.PaymentAmount, TransactionReference = reference });

        // Act + Assert
        Assert.Throws<DbUpdateException>(() => CreateRepository().Add(second));
    }
}
