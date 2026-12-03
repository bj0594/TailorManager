using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// The same tests for every implementation of INotificationRepository.
public abstract class NotificationRepositoryContractTests
{
    protected abstract INotificationRepository CreateRepository();

    // Reads through a new repository, so nothing comes from what EF remembers.
    protected virtual INotificationRepository Reopen(INotificationRepository repository) => repository;

    [Fact]
    public void GetForEmployee_TwoEmployees_ReturnsOnlyTheirs()
    {
        // Arrange
        var repository = CreateRepository();
        var employeeId = Guid.NewGuid();
        var theirs = TestData.NewNotification(employeeId, new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero));
        repository.Add(theirs);
        repository.Add(TestData.NewNotification(Guid.NewGuid(), theirs.CreatedAt));

        // Act
        var found = Reopen(repository).GetForEmployee(employeeId);

        // Assert
        Assert.Equal(theirs.Id, Assert.Single(found).Id);
    }

    [Fact]
    public void Update_ReadAt_SavesIt()
    {
        // Arrange
        var repository = CreateRepository();
        var notification = TestData.NewNotification(Guid.NewGuid(), new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero));
        repository.Add(notification);
        var readAt = notification.CreatedAt.AddHours(1);

        // Act
        notification.ReadAt = readAt;
        repository.Update(notification);

        // Assert
        Assert.Equal(readAt, Reopen(repository).GetById(notification.Id)!.ReadAt);
    }
}

// The contract tests against FakeNotificationRepository, the list in memory the other tests use.
public class FakeNotificationRepositoryTests : NotificationRepositoryContractTests
{
    protected override INotificationRepository CreateRepository() => new FakeNotificationRepository();
}
