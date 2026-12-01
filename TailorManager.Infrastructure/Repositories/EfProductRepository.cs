using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Infrastructure;

// The fixed product list in PostgreSQL (HasData in TailorManagerDbContext). ProductRepositoryContractTests runs against it.
public class EfProductRepository : IProductRepository
{
    private readonly TailorManagerDbContext _db;

    public EfProductRepository(TailorManagerDbContext db) => _db = db;

    // The filter runs in the database: Contains on the integer array becomes = ANY(...).
    public List<Product> GetAll(OrderType? orderType = null) =>
        orderType is null
            ? _db.Products.ToList()
            : _db.Products.Where(p => p.OrderTypes.Contains(orderType.Value)).ToList();

    public Product? GetById(Guid id) => _db.Products.Find(id);
}
