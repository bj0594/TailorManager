using TailorManager.Core;

namespace TailorManager.Tests;

// CustomerService with fake repositories: adding, finding and getting customers.
public class CustomerServiceTests
{
    // The services with fake repositories (TestData/FakeServices.cs).
    private readonly FakeServices _app = new();
    private readonly CustomerService _service;

    public CustomerServiceTests()
    {
        _service = _app.Customers;
    }

    [Fact]
    public void AddCustomer_ValidInput_ReturnsTheCustomer()
    {
        // Act
        var customer = _service.AddCustomer(Examples.CustomerName, Examples.CustomerPhone, Examples.CustomerEmail, Examples.CustomerAddress);

        // Assert
        Assert.Equal(Examples.CustomerName, customer.Name);
    }

    [Fact]
    public void GetCustomer_ExistingId_ReturnsThatCustomer()
    {
        // Arrange
        _app.AddCustomer(Examples.OtherCustomerName);
        var customer = _app.AddCustomer();

        // Act
        var found = _service.GetCustomer(customer.Id);

        // Assert
        Assert.Equal(customer.Id, found.Id);
    }

    [Theory]
    [InlineData(Examples.CustomerName)]
    [InlineData(Examples.CustomerPhone)]
    [InlineData(Examples.CustomerEmail)]
    public void FindCustomers_ByNamePhoneOrEmail_ReturnsOnlyMatching(string searchTerm)
    {
        // Arrange
        var match = _app.AddCustomer();
        _service.AddCustomer(Examples.OtherCustomerName, Examples.OtherCustomerPhone, Examples.OtherCustomerEmail, Examples.CustomerAddress);

        // Act
        var result = _service.FindCustomers(searchTerm);

        // Assert
        Assert.Equal(match.Id, Assert.Single(result).Id);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("phone")]
    public void AddCustomer_MissingField_ThrowsArgumentException(string field)
    {
        // Arrange: the example customer, with one field empty
        var name = field == "name" ? "" : Examples.CustomerName;
        var phone = field == "phone" ? "" : Examples.CustomerPhone;
        var email = field == "email" ? "" : Examples.CustomerEmail;
        var address = field == "address" ? "" : Examples.CustomerAddress;

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() => _service.AddCustomer(name, phone, email, address));
        Assert.Equal($"The {field} is required.", error.Message);
    }

    [Fact]
    public void GetCustomer_UnknownId_ThrowsCustomerNotFoundException()
    {
        // Act + Assert
        Assert.Throws<CustomerNotFoundException>(() => _service.GetCustomer(Guid.NewGuid()));
    }

    [Fact]
    public void FindCustomers_NoSearchTerm_ReturnsEveryCustomer()
    {
        // Arrange
        _app.AddCustomer();
        _app.AddCustomer(Examples.OtherCustomerName);

        // Act
        var result = _service.FindCustomers(null);

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void UpdateCustomer_ValidInput_ChangesTheDetails()
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act: Anna has a new phone number
        _service.UpdateCustomer(customer.Id, Examples.CustomerName, Examples.CorrectedPhone, Examples.CustomerEmail, Examples.CustomerAddress);

        // Assert
        var found = _service.GetCustomer(customer.Id);
        Assert.Equal(Examples.CorrectedPhone, found.Phone);
        Assert.Equal(Examples.CustomerName, found.Name);
    }

    [Theory]
    [InlineData("name")]
    [InlineData("phone")]
    public void UpdateCustomer_MissingField_ThrowsAndChangesNothing(string field)
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act + Assert: the same rules as a new customer
        var error = Assert.Throws<ArgumentException>(() => _service.UpdateCustomer(customer.Id,
            field == "name" ? "" : Examples.CustomerName,
            field == "phone" ? "" : Examples.CorrectedPhone,
            field == "email" ? "" : Examples.CustomerEmail,
            field == "address" ? "" : Examples.CustomerAddress));
        Assert.Equal($"The {field} is required.", error.Message);
        Assert.Equal(Examples.CustomerPhone, _service.GetCustomer(customer.Id).Phone);
    }

    [Fact]
    public void AddCustomer_WithoutEmailAndAddress_AddsTheCustomer()
    {
        // Act: a customer who only gives a name and a phone number (less personal data, GDPR)
        var customer = _service.AddCustomer(Examples.CustomerName, Examples.CustomerPhone, "", "");

        // Assert
        Assert.Equal("", _service.GetCustomer(customer.Id).Email);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1234")]
    public void AddCustomer_PhoneThatIsNotANumber_Throws(string phone)
    {
        // Act
        var ex = Assert.Throws<ArgumentException>(() =>
            _service.AddCustomer(Examples.CustomerName, phone, Examples.CustomerEmail, Examples.CustomerAddress));

        // Assert
        Assert.Equal("The phone number is not valid.", ex.Message);
    }
}
