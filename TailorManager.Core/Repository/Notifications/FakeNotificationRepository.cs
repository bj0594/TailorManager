namespace TailorManager.Core.Repository;

// Keeps the notifications in memory, for the tests.
public class FakeNotificationRepository : INotificationRepository
{
    public void Add(Notification notification) => throw new NotImplementedException();

    public List<Notification> GetForEmployee(Guid employeeId) => throw new NotImplementedException();

    public Notification? GetById(Guid id) => throw new NotImplementedException();

    public void Update(Notification notification) => throw new NotImplementedException();
}
