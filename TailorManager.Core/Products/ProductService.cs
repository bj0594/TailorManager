using TailorManager.Core.Repository;

namespace TailorManager.Core;

// The product list (§4). The list is fixed data, so the service only reads it.
public class ProductService
{
    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository) => _repository = repository;

    // Sorted here, not in the repository, so the database's collation does not decide the order.
    public IReadOnlyList<Product> ListProducts(OrderType? orderType) =>
        _repository.GetAll(orderType).OrderBy(p => p.Name, StringComparer.Ordinal).ToList();

    // The work by the hour, for the timer on an order.
    public IReadOnlyList<Product> ListHourly() =>
        _repository.GetAll().Where(p => p.Kind == ProductKind.Hourly).OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
}
