namespace TailorManager.Core.Repository;

// Where the products are kept: FakeProductRepository in memory for the tests, EfProductRepository in PostgreSQL.
// The list is fixed data, so there is nothing to add or change (§6).
public interface IProductRepository
{
    // Every product, or only the ones that belong to the order type.
    List<Product> GetAll(OrderType? orderType = null);

    Product? GetById(Guid id);
}
