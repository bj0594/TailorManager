using TailorManager.Core.Repository;
using TailorManager.Infrastructure;

namespace TailorManager.Tests;

// The notification contract tests against PostgreSQL.
public class EfNotificationRepositoryTests : NotificationRepositoryContractTests, IClassFixture<EfDatabaseFixture>
{
    private readonly EfDatabaseFixture _db;

    public EfNotificationRepositoryTests(EfDatabaseFixture db) => _db = db;

    protected override INotificationRepository CreateRepository() => new EfNotificationRepository(_db.CreateContext());

    protected override INotificationRepository Reopen(INotificationRepository repository) => CreateRepository();
}
