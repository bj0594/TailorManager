using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// The same tests for every implementation of ICustomerRepository.
public abstract class CustomerRepositoryContractTests
{
    protected abstract ICustomerRepository CreateRepository();

    // Reads through a new repository, so nothing comes from what EF remembers.
    protected virtual ICustomerRepository Reopen(ICustomerRepository repository) => repository;

    [Fact]
    public void Add_ThenGetById_ReturnsTheSameObject()
    {
        // Arrange
        var repository = CreateRepository();
        var customer = TestData.NewCustomer();

        // Act
        repository.Add(customer);

        // Assert
        var found = repository.GetById(customer.Id);
        Assert.NotNull(found);
        Assert.Equal(Examples.CustomerName, found.Name);
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNull()
    {
        // Arrange
        var repository = CreateRepository();

        // Act
        var found = repository.GetById(Guid.NewGuid());

        // Assert
        Assert.Null(found);
    }

    [Fact]
    public void GetAll_AfterTwoAdded_ContainsBoth()
    {
        // Arrange
        var repository = CreateRepository();
        var first = TestData.NewCustomer();
        var second = TestData.NewCustomer(Examples.OtherCustomerName);
        repository.Add(first);
        repository.Add(second);

        // Act
        var all = repository.GetAll();

        // Assert
        Assert.Contains(all, c => c.Id == first.Id);
        Assert.Contains(all, c => c.Id == second.Id);
    }

    [Fact]
    public void Find_ByName_ReturnsOnlyMatching()
    {
        // Arrange
        var repository = CreateRepository();
        var searchTerm = Guid.NewGuid().ToString();
        var match = TestData.NewCustomer(searchTerm);
        repository.Add(match);
        repository.Add(TestData.NewCustomer(Examples.OtherCustomerName));

        // Act
        var found = repository.Find(searchTerm);

        // Assert
        Assert.Equal(match.Id, Assert.Single(found).Id);
    }

    [Fact]
    public void Find_PartOfTheNameInOtherLetters_FindsTheCustomer()
    {
        // Arrange: a name nobody else has, because the EF tests share one database
        var repository = CreateRepository();
        var part = Guid.NewGuid().ToString("N")[..10];
        var match = TestData.NewCustomer($"Anna {part} Hansen");
        repository.Add(match);
        repository.Add(TestData.NewCustomer(Examples.OtherCustomerName));

        // Act: the front desk types a part of the name, in capital letters
        var found = repository.Find(part.ToUpperInvariant());

        // Assert
        Assert.Equal(match.Id, Assert.Single(found).Id);
    }

    [Theory]
    [InlineData("phone")]
    [InlineData("email")]
    public void Find_ByPhoneOrEmail_ReturnsOnlyMatching(string field)
    {
        // Arrange: a new phone and email each time, because the EF tests share one database
        var repository = CreateRepository();
        var match = TestData.NewCustomer();
        match.Phone = Guid.NewGuid().ToString("N")[..8];
        match.Email = $"{Guid.NewGuid():N}@example.com";
        repository.Add(match);
        repository.Add(TestData.NewCustomer(Examples.OtherCustomerName));

        // Act
        var found = repository.Find(field == "phone" ? match.Phone : match.Email);

        // Assert
        Assert.Equal(match.Id, Assert.Single(found).Id);
    }

    [Fact]
    public void FindByPhone_WithCountryCodeAndSpaces_FindsTheCustomer()
    {
        // Arrange: a number of its own, because the database is shared by the tests in the class.
        // The customer was registered with spaces, and Twilio sends the number with +47.
        var repository = CreateRepository();
        var number = Random.Shared.Next(90000000, 99999999).ToString();
        var customer = TestData.NewCustomer();
        customer.Phone = $"{number[..3]} {number[3..5]} {number[5..]}";
        repository.Add(customer);

        // Act
        var found = repository.FindByPhone($"+47{number}");

        // Assert
        Assert.Equal(customer.Id, Assert.Single(found).Id);
    }

    [Fact]
    public void Update_ChangedDetails_AreSaved()
    {
        // Arrange
        var repository = CreateRepository();
        var customer = TestData.NewCustomer();
        repository.Add(customer);

        // Act
        customer.Phone = Examples.CorrectedPhone;
        repository.Update(customer);

        // Assert
        Assert.Equal(Examples.CorrectedPhone, Reopen(repository).GetById(customer.Id)!.Phone);
    }
}

// The contract tests against FakeCustomerRepository, the list in memory the other tests use.
public class FakeCustomerRepositoryTests : CustomerRepositoryContractTests
{
    protected override ICustomerRepository CreateRepository() => new FakeCustomerRepository();
}
