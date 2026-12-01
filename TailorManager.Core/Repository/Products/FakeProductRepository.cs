namespace TailorManager.Core.Repository;

// Keeps the products in memory, for the tests. It starts with the fixed list, like the database.
public class FakeProductRepository : IProductRepository
{
    private readonly List<Product> _products = ProductCatalog.All.ToList();

    public List<Product> GetAll(OrderType? orderType = null) => throw new NotImplementedException();

    public Product? GetById(Guid id) => throw new NotImplementedException();
}
