using TailorManager.Core.Repository;

namespace TailorManager.Core;

// The product list (§4). The list is fixed data, so the service only reads it.
public class ProductService
{
    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository) => _repository = repository;

    public IReadOnlyList<Product> ListProducts(OrderType? orderType) => throw new NotImplementedException();
}
