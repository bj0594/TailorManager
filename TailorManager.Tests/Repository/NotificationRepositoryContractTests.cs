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
}

// The contract tests against FakeNotificationRepository, the list in memory the other tests use.
public class FakeNotificationRepositoryTests : NotificationRepositoryContractTests
{
    protected override INotificationRepository CreateRepository() => new FakeNotificationRepository();
}
