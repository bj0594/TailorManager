using Microsoft.EntityFrameworkCore;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Infrastructure;

// The notifications in PostgreSQL. NotificationRepositoryContractTests runs against it (EfNotificationRepositoryTests).
public class EfNotificationRepository : INotificationRepository
{
    private readonly TailorManagerDbContext _db;

    public EfNotificationRepository(TailorManagerDbContext db) => _db = db;

    public void Add(Notification notification)
    {
        _db.Notifications.Add(notification);
        _db.SaveChanges();
    }

    // The filter runs in the database, with the index on EmployeeId.
    public List<Notification> GetForEmployee(Guid employeeId) => _db.Notifications.Where(n => n.EmployeeId == employeeId).ToList();

    public Notification? GetById(Guid id) => _db.Notifications.Find(id);

    // A notification read through this repository is tracked. One from somewhere else (Detached) is attached first.
    public void Update(Notification notification)
    {
        if (_db.Entry(notification).State == EntityState.Detached)
        {
            _db.Notifications.Update(notification);
        }
        _db.SaveChanges();
    }
}
