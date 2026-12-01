using TailorManager.Core.Repository;
using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// The product contract tests against PostgreSQL, where the migration has seeded the fixed list.
public class EfProductRepositoryTests : ProductRepositoryContractTests, IClassFixture<EfDatabaseFixture>
{
    private readonly EfDatabaseFixture _db;

    public EfProductRepositoryTests(EfDatabaseFixture db) => _db = db;

    protected override IProductRepository CreateRepository() => new EfProductRepository(_db.CreateContext());
}
