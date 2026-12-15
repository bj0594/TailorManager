using System.Net;
using System.Text.Json;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The customers without the API, through CustomerService and OrderService in the demo shop. Kari is logged in.
public class DemoCustomersClientTests : DemoTestBase
{
    private readonly DemoCustomersClient _client;

    public DemoCustomersClientTests()
    {
        _client = new DemoCustomersClient(_shop, _tokens);
        LogIn(_kari);
    }

    [Fact]
    public async Task AddCustomerAsync_NewCustomer_ReturnsIt()
    {
        // Act
        var customer = await _client.AddCustomerAsync("Anna Hansen", "98765432", "anna@example.com", "Storgata 1, 0155 Oslo");

        // Assert
        Assert.Equal("Anna Hansen", customer.Name);
        Assert.Equal(customer.Id, Assert.Single(_shop.Customers.FindCustomers(null)).Id);
    }

    [Fact]
    public async Task AddCustomerAsync_NoName_ThrowsBadRequestWithTheMessage()
    {
        // Act
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => _client.AddCustomerAsync("", "98765432", "", ""));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);
        Assert.Equal("The name is required.", ex.Message);
    }

    [Fact]
    public async Task FindCustomersAsync_SearchTerm_ReturnsTheMatch()
    {
        // Arrange
        AddCustomer();
        var per = _shop.Customers.AddCustomer("Per Olsen", "41234567", "", "");

        // Act
        var customers = await _client.FindCustomersAsync("Per Olsen");

        // Assert
        Assert.Equal(per.Id, Assert.Single(customers).Id);
    }

    [Fact]
    public async Task GetCustomerAsync_Known_ReturnsIt()
    {
        // Arrange
        var anna = AddCustomer();

        // Act
        var customer = await _client.GetCustomerAsync(anna.Id);

        // Assert
        Assert.Equal("98765432", customer.Phone);
    }

    [Fact]
    public async Task UpdateCustomerAsync_NewPhone_ReturnsIt()
    {
        // Arrange
        var anna = AddCustomer();

        // Act
        var customer = await _client.UpdateCustomerAsync(anna.Id, anna.Name, "99887766", anna.Email, anna.Address);

        // Assert
        Assert.Equal("99887766", customer.Phone);
        Assert.Equal("99887766", _shop.Customers.GetCustomer(anna.Id).Phone);
    }

    [Fact]
    public async Task ExportCustomerAsync_WithAnOrder_HasTheCustomerAndTheOrder()
    {
        // Arrange
        var anna = AddCustomer();
        AddOrder(customer: anna);

        // Act
        var json = await _client.ExportCustomerAsync(anna.Id);

        // Assert
        using var export = JsonDocument.Parse(json);
        Assert.Equal("Anna Hansen", export.RootElement.GetProperty("customer").GetProperty("name").GetString());
        Assert.Equal(1, export.RootElement.GetProperty("orders").GetArrayLength());
    }

    [Fact]
    public async Task AnonymizeCustomerAsync_NoOpenOrders_RemovesTheName()
    {
        // Arrange
        var anna = AddCustomer();

        // Act
        var customer = await _client.AnonymizeCustomerAsync(anna.Id);

        // Assert
        Assert.Equal("Anonymized customer", customer.Name);
    }

    [Fact]
    public async Task AnonymizeCustomerAsync_OpenOrder_ThrowsConflictWithTheMessage()
    {
        // Arrange
        var anna = AddCustomer();
        AddOrder(customer: anna);

        // Act
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => _client.AnonymizeCustomerAsync(anna.Id));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);
        Assert.Equal("The customer has orders that are not delivered.", ex.Message);
    }
}
