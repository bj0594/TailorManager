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

    public IReadOnlyList<Notification> ListNotifications(User employee) => throw new NotImplementedException();
}
