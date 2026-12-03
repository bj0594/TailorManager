using TailorManager.Core.Repository;

namespace TailorManager.Core;

// The logged-in employee's notifications (§4): the list on the Workshop start page, and marking one read.
public class NotificationService
{
    private readonly INotificationRepository _repository;
    private readonly TimeProvider _clock;

    public NotificationService(INotificationRepository repository, TimeProvider? clock = null)
    {
        _repository = repository;
        _clock = clock ?? TimeProvider.System;
    }

    // Unread first, then newest first (§5, My notifications).
    public IReadOnlyList<Notification> ListNotifications(User employee) =>
        _repository.GetForEmployee(employee.Id)
            .OrderBy(n => n.ReadAt is not null)
            .ThenByDescending(n => n.CreatedAt)
            .ToList();

    public Notification MarkRead(Guid id, User employee)
    {
        // Another employee's notification is not found either (§5, Mark another employee's notification read).
        var notification = _repository.GetById(id);
        if (notification is null || notification.EmployeeId != employee.Id)
        {
            throw new NotificationNotFoundException(id);
        }
        notification.ReadAt = _clock.GetUtcNow();
        _repository.Update(notification);
        return notification;
    }
}
