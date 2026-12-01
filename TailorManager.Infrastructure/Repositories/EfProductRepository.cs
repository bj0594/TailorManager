using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Infrastructure;

// The fixed product list in PostgreSQL (HasData in TailorManagerDbContext). ProductRepositoryContractTests runs against it.
public class EfProductRepository : IProductRepository
{
    private readonly TailorManagerDbContext _db;

    public EfProductRepository(TailorManagerDbContext db) => _db = db;

    public List<Product> GetAll(OrderType? orderType = null) => throw new NotImplementedException();

    public Product? GetById(Guid id) => throw new NotImplementedException();
}
