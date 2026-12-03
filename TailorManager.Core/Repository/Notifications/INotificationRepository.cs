namespace TailorManager.Core.Repository;

// Where the notifications are kept: FakeNotificationRepository in memory for the tests, EfNotificationRepository in PostgreSQL.
public interface INotificationRepository
{
    void Add(Notification notification);

    // The employee's notifications, in no particular order. NotificationService sorts them.
    List<Notification> GetForEmployee(Guid employeeId);

    Notification? GetById(Guid id);

    void Update(Notification notification);
}
