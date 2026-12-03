using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Infrastructure;

// The notifications in PostgreSQL. NotificationRepositoryContractTests runs against it (EfNotificationRepositoryTests).
public class EfNotificationRepository : INotificationRepository
{
    private readonly TailorManagerDbContext _db;

    public EfNotificationRepository(TailorManagerDbContext db) => _db = db;

    public void Add(Notification notification) => throw new NotImplementedException();

    public List<Notification> GetForEmployee(Guid employeeId) => throw new NotImplementedException();

    public Notification? GetById(Guid id) => throw new NotImplementedException();

    public void Update(Notification notification) => throw new NotImplementedException();
}
