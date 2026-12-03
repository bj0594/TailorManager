namespace TailorManager.Core.Repository;

// Keeps the notifications in memory, for the tests.
public class FakeNotificationRepository : INotificationRepository
{
    private readonly List<Notification> _notifications = [];

    public void Add(Notification notification) => _notifications.Add(notification);

    public List<Notification> GetForEmployee(Guid employeeId) => _notifications.Where(n => n.EmployeeId == employeeId).ToList();

    public Notification? GetById(Guid id) => _notifications.FirstOrDefault(n => n.Id == id);

    // The objects in the list are the ones the services change, so there is nothing to save.
    public void Update(Notification notification)
    {
    }
}
