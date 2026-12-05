using System.Net;
using System.Net.Http.Json;

namespace TailorManager.Tests;

// Starts the API in memory with the fake repository, so the tests need no database.
public class CustomersApiTests : ApiTestBase
{
    [Fact]
    public async Task PostCustomers_ValidCustomer_ReturnsCreated()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();

        // Act
        var response = await client.PostAsJsonAsync("/customers", ApiTestData.NewCustomerRequest());

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CustomerResponse>();
        Assert.Equal(Examples.CustomerName, body?.Name);
    }

    [Fact]
    public async Task PostCustomers_WithoutToken_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/customers", ApiTestData.NewCustomerRequest());

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostCustomers_NotFrontDesk_ReturnsForbidden()
    {
        // Arrange: a logged-in user without the role
        var user = await _factory.LogInAsWorkshopAsync();

        // Act
        var response = await user.PostAsJsonAsync("/customers", ApiTestData.NewCustomerRequest());

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetCustomer_ExistingId_ReturnsOk()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();

        // Act
        var response = await client.GetAsync($"/customers/{customer.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CustomerResponse>();
        Assert.Equal(customer.Id, body!.Id);
    }

    [Fact]
    public async Task GetCustomers_WithSearchTerm_ReturnsOnlyMatching()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var match = await client.CreateCustomerAsync();
        await client.CreateCustomerAsync(Examples.OtherCustomerName);

        // Act
        var response = await client.GetAsync($"/customers?searchTerm={Uri.EscapeDataString(Examples.CustomerName)}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<List<CustomerResponse>>();
        Assert.Equal(match.Id, Assert.Single(body!).Id);
    }

    [Fact]
    public async Task PostCustomers_EmptyName_ReturnsBadRequest()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();

        // Act
        var response = await client.PostAsJsonAsync("/customers", ApiTestData.NewCustomerRequest(name: ""));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCustomer_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();

        // Act
        var response = await client.GetAsync($"/customers/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetCustomers_StorageUnavailable_ReturnsServiceUnavailable()
    {
        // Arrange
        var client = await _factory.WithBrokenStorage().LogInAsFrontDeskAsync();

        // Act
        var response = await client.GetAsync($"/customers?searchTerm={Uri.EscapeDataString(Examples.CustomerName)}");

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task GetCustomers_NoSearchTerm_ReturnsEveryCustomer()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        await client.CreateCustomerAsync();
        await client.CreateCustomerAsync(Examples.OtherCustomerName);

        // Act
        var response = await client.GetAsync("/customers");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<List<CustomerResponse>>();
        Assert.Equal(2, body!.Count);
    }

    [Fact]
    public async Task GetCustomers_NotFrontDesk_ReturnsForbidden()
    {
        // Arrange: the search is for the front desk only (api.md)
        var user = await _factory.LogInAsWorkshopAsync();

        // Act
        var response = await user.GetAsync("/customers");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PutCustomers_ValidInput_ReturnsOk()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();

        // Act: Anna has a new phone number
        var response = await client.PutAsJsonAsync($"/customers/{customer.Id}",
            new { name = Examples.CustomerName, phone = Examples.CorrectedPhone, email = Examples.CustomerEmail, address = Examples.CustomerAddress });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<CustomerResponse>();
        Assert.Equal(Examples.CorrectedPhone, body!.Phone);
    }

    [Fact]
    public async Task PutCustomers_NotFrontDesk_ReturnsForbidden()
    {
        // Arrange: Kari makes the customer, and Ola tries to change it
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var customer = await frontDesk.CreateCustomerAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();

        // Act
        var response = await workshop.PutAsJsonAsync($"/customers/{customer.Id}", ApiTestData.NewCustomerRequest());

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetCustomersExport_FrontDesk_ReturnsTheCustomerAndTheirOrders()
    {
        // Arrange: Anna asks for what the shop has stored about her
        var client = await _factory.LogInAsFrontDeskAsync();
        var order = await client.CreateOrderAsync();

        // Act
        var response = await client.GetAsync($"/customers/{order.CustomerId}/export");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var export = await response.Content.ReadFromJsonAsync<CustomerExportResponse>();
        Assert.Equal(Examples.CustomerName, export!.Customer.Name);
        Assert.Equal(order.Id, Assert.Single(export.Orders).Id);
    }

    [Fact]
    public async Task PostCustomersAnonymize_AllDelivered_ReturnsOkWithTheAnonymousCustomer()
    {
        // Arrange: Anna's only order is delivered
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderReadyForPickupAsync(workshop);
        (await frontDesk.RegisterPaymentAsync(order.Id)).EnsureSuccessStatusCode();

        // Act
        var response = await frontDesk.PostAsync($"/customers/{order.CustomerId}/anonymize", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var customer = await response.Content.ReadFromJsonAsync<CustomerResponse>();
        Assert.Equal("Anonymized customer", customer!.Name);
        Assert.Equal("", customer.Email);
    }

    [Fact]
    public async Task PostCustomersAnonymize_OrderNotDelivered_ReturnsConflict()
    {
        // Arrange: the order is still at the counter
        var client = await _factory.LogInAsFrontDeskAsync();
        var order = await client.CreateOrderAsync();

        // Act
        var response = await client.PostAsync($"/customers/{order.CustomerId}/anonymize", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The customer has orders that are not delivered.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }
}
