using System.Net;
using System.Text.Json;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Tests the real client against answers the test gives it, so no API has to run.
public class CustomersClientTests
{
    private readonly StubHttpMessageHandler _handler = new();
    private readonly CustomersClient _client;

    public CustomersClientTests()
    {
        _client = new CustomersClient(_handler.CreateHttpClient(), new TokenStore());
    }

    [Fact]
    public async Task FindCustomersAsync_ApiReturnsTwo_ReturnsBoth()
    {
        // Arrange
        _handler.Respond("/customers", TestDtos.ToJson(new[] { TestDtos.NewCustomer(), TestDtos.NewCustomer(Examples.OtherCustomerName) }));

        // Act
        var result = await _client.FindCustomersAsync();

        // Assert
        Assert.Equal(2, result.Count);
        _handler.AssertSent(HttpMethod.Get, "/customers");
    }

    [Fact]
    public async Task FindCustomersAsync_LoggedIn_SendsTheToken()
    {
        // Arrange
        var client = new CustomersClient(_handler.CreateHttpClient(), new TokenStore { Token = "abc" });
        _handler.Respond("/customers", "[]");

        // Act
        await client.FindCustomersAsync();

        // Assert
        Assert.Equal("Bearer abc", _handler.Requests.Single().Headers.Authorization?.ToString());
    }

    [Fact]
    public async Task AddCustomerAsync_Valid_PostsTheFields()
    {
        // Arrange
        _handler.Respond("/customers", TestDtos.ToJson(TestDtos.NewCustomer()), HttpStatusCode.Created);

        // Act
        var result = await _client.AddCustomerAsync(Examples.CustomerName, Examples.CustomerPhone, Examples.CustomerEmail, Examples.CustomerAddress);

        // Assert
        _handler.AssertSent(HttpMethod.Post, "/customers");
        Assert.Equal(Examples.CustomerName, JsonDocument.Parse(_handler.Bodies.Single()!).RootElement.GetProperty("name").GetString());
        Assert.Equal(Examples.CustomerName, result.Name);
    }

    [Fact]
    public async Task GetCustomerAsync_ExistingId_ReadsIt()
    {
        // Arrange
        var customer = TestDtos.NewCustomer();
        _handler.Respond($"/customers/{customer.Id}", TestDtos.ToJson(customer));

        // Act
        var result = await _client.GetCustomerAsync(customer.Id);

        // Assert
        _handler.AssertSent(HttpMethod.Get, $"/customers/{customer.Id}");
        Assert.Equal(Examples.CustomerName, result.Name);
    }

    [Fact]
    public async Task FindCustomersAsync_WithSearchTerm_SendsItInTheQuery()
{
        // Arrange
        _handler.Respond("/customers", "[]");

        // Act
        await _client.FindCustomersAsync(Examples.CustomerName);

        // Assert
        Assert.Contains("?searchTerm=Anna%20Hansen", _handler.Requests[0].RequestUri!.Query);
    }

    [Fact]
    public async Task UpdateCustomerAsync_Always_PutsTheFields()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/customers/{id}", TestDtos.ToJson(TestDtos.NewCustomer() with { Id = id, Phone = Examples.CorrectedPhone }));

        // Act
        var result = await _client.UpdateCustomerAsync(id, Examples.CustomerName, Examples.CorrectedPhone, Examples.CustomerEmail, Examples.CustomerAddress);

        // Assert
        _handler.AssertSent(HttpMethod.Put, $"/customers/{id}");
        Assert.Equal(Examples.CorrectedPhone, JsonDocument.Parse(_handler.Bodies.Single()!).RootElement.GetProperty("phone").GetString());
        Assert.Equal(Examples.CorrectedPhone, result.Phone);
    }

    [Fact]
    public async Task ExportCustomerAsync_Always_ReadsTheJson()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/customers/{id}/export", """{ "customer": { "name": "Anna Hansen" }, "orders": [] }""");

        // Act
        var json = await _client.ExportCustomerAsync(id);

        // Assert: the JSON as the API sent it, to be saved as a file
        _handler.AssertSent(HttpMethod.Get, $"/customers/{id}/export");
        Assert.Contains(Examples.CustomerName, json);
    }

    [Fact]
    public async Task AnonymizeCustomerAsync_Always_PostsAndReadsTheCustomer()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/customers/{id}/anonymize", TestDtos.ToJson(new CustomerDto(id, "Anonymized customer", "", "", "")));

        // Act
        var customer = await _client.AnonymizeCustomerAsync(id);

        // Assert
        _handler.AssertSent(HttpMethod.Post, $"/customers/{id}/anonymize");
        Assert.Equal("Anonymized customer", customer.Name);
    }
}
