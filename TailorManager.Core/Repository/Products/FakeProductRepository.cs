namespace TailorManager.Core.Repository;

// Keeps the products in memory, for the tests. It starts with the fixed list, like the database.
public class FakeProductRepository : IProductRepository
{
    private readonly List<Product> _products = ProductCatalog.All.ToList();

    public List<Product> GetAll(OrderType? orderType = null) =>
        _products.Where(p => orderType is null || p.OrderTypes.Contains(orderType.Value)).ToList();

    public Product? GetById(Guid id) => _products.FirstOrDefault(p => p.Id == id);
}
