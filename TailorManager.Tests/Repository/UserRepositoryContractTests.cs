using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// The same tests for every implementation of IUserRepository.
public abstract class UserRepositoryContractTests
{
    protected abstract IUserRepository CreateRepository();

    // Reads through a new repository, so nothing comes from what EF remembers. The fake keeps its list, so it reads from the same one.
    protected virtual IUserRepository Reopen(IUserRepository repository) => repository;

    [Fact]
    public void GetByUsername_AfterAdd_ReturnsTheUser()
    {
        // Arrange
        var repository = CreateRepository();
        var username = $"user-{Guid.NewGuid()}";
        repository.Add(new User { Id = Guid.NewGuid(), Username = username, PasswordHash = "hash" });

        // Act
        var user = repository.GetByUsername(username);

        // Assert
        Assert.Equal("hash", user?.PasswordHash);
    }

    [Fact]
    public void GetByUsername_AfterAdd_KeepsTheNamesAndTheRole()
    {
        // Arrange
        var repository = CreateRepository();
        var username = $"user-{Guid.NewGuid()}";
        repository.Add(new User { Id = Guid.NewGuid(), Username = username, PasswordHash = "hash", FirstName = "Kari", LastName = "Nordmann", Role = Roles.FrontDesk });

        // Act
        var user = repository.GetByUsername(username);

        // Assert
        Assert.Equal("Kari", user?.FirstName);
        Assert.Equal("Nordmann", user?.LastName);
        Assert.Equal(Roles.FrontDesk, user?.Role);
    }

    [Fact]
    public void GetByUsername_Unknown_ReturnsNull()
    {
        // Act
        var user = CreateRepository().GetByUsername($"nobody-{Guid.NewGuid()}");

        // Assert
        Assert.Null(user);
    }

    [Fact]
    public void GetByRole_OneOfEachRole_ReturnsOnlyThatRole()
    {
        // Arrange. The other tests' users can be in the same database, so the test looks for its own.
        var repository = CreateRepository();
        var workshop = TestData.NewEmployee(Roles.Workshop);
        var frontDesk = TestData.NewEmployee(Roles.FrontDesk);
        repository.Add(workshop);
        repository.Add(frontDesk);

        // Act
        var ids = repository.GetByRole(Roles.Workshop).Select(u => u.Id).ToList();

        // Assert
        Assert.Contains(workshop.Id, ids);
        Assert.DoesNotContain(frontDesk.Id, ids);
    }

    [Fact]
    public void HasAny_OneUser_ReturnsTrue()
    {
        // Arrange. The database is shared by the tests in the class, so the test only checks the answer with a user.
        var repository = CreateRepository();
        repository.Add(TestData.NewEmployee());

        // Act
        var any = repository.HasAny();

        // Assert
        Assert.True(any);
    }

    [Fact]
    public void Update_Deactivated_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var user = TestData.NewEmployee();
        repository.Add(user);

        // Act
        user.IsDeactivated = true;
        repository.Update(user);

        // Assert
        Assert.True(Reopen(repository).GetByUsername(user.Username)!.IsDeactivated);
    }

    [Fact]
    public void GetById_AfterAdd_ReturnsTheUser()
    {
        // Arrange
        var repository = CreateRepository();
        var user = TestData.NewEmployee();
        repository.Add(user);

        // Act
        var found = Reopen(repository).GetById(user.Id);

        // Assert
        Assert.Equal(user.Username, found?.Username);
    }

    [Fact]
    public void GetAll_TwoUsers_ContainsBoth()
    {
        // Arrange. The other tests' users can be in the same database, so the test looks for its own.
        var repository = CreateRepository();
        var first = TestData.NewEmployee(Roles.FrontDesk);
        var second = TestData.NewEmployee(Roles.Workshop);
        repository.Add(first);
        repository.Add(second);

        // Act
        var ids = repository.GetAll().Select(u => u.Id).ToList();

        // Assert
        Assert.Contains(first.Id, ids);
        Assert.Contains(second.Id, ids);
    }
}

// The contract tests against FakeUserRepository, the list in memory the other tests use.
public class FakeUserRepositoryTests : UserRepositoryContractTests
{
    protected override IUserRepository CreateRepository() => new FakeUserRepository();
}
