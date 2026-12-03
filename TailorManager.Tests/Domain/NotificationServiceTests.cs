using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// NotificationService with the fake repository (§5, My notifications).
public class NotificationServiceTests
{
    private readonly FakeNotificationRepository _repository = new();
    private readonly TestClock _clock = new();
    private readonly NotificationService _service;
    private readonly User _employee = TestData.NewEmployee(Roles.Workshop);

    public NotificationServiceTests()
    {
        _service = new NotificationService(_repository, _clock);
    }

    [Fact]
    public void ListNotifications_ReadAndUnread_ReturnsUnreadFirstThenNewest()
    {
        // Arrange: a read one that is newest, two unread ones, and one for another employee
        var read = TestData.NewNotification(_employee.Id, _clock.Now.AddHours(2), readAt: _clock.Now.AddHours(3));
        var unreadOlder = TestData.NewNotification(_employee.Id, _clock.Now);
        var unreadNewer = TestData.NewNotification(_employee.Id, _clock.Now.AddHours(1));
        foreach (var notification in new[] { read, unreadOlder, unreadNewer, TestData.NewNotification(Guid.NewGuid(), _clock.Now) })
        {
            _repository.Add(notification);
        }

        // Act
        var notifications = _service.ListNotifications(_employee);

        // Assert
        Assert.Equal(new[] { unreadNewer.Id, unreadOlder.Id, read.Id }, notifications.Select(n => n.Id));
    }

    [Fact]
    public void MarkRead_MyNotification_SetsReadAt()
    {
        // Arrange
        var notification = TestData.NewNotification(_employee.Id, _clock.Now);
        _repository.Add(notification);
        _clock.Advance(TimeSpan.FromMinutes(5));

        // Act
        var result = _service.MarkRead(notification.Id, _employee);

        // Assert
        Assert.Equal(_clock.Now, result.ReadAt);
    }

    [Fact]
    public void MarkRead_AnotherEmployeesNotification_ThrowsNotificationNotFoundException()
    {
        // Arrange
        var notification = TestData.NewNotification(Guid.NewGuid(), _clock.Now);
        _repository.Add(notification);

        // Act + Assert
        Assert.Throws<NotificationNotFoundException>(() => _service.MarkRead(notification.Id, _employee));
        Assert.Null(notification.ReadAt);
    }
}
