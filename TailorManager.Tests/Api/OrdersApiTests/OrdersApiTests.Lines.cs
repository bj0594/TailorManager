using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// POST /orders with lines, order numbers and reclamations (api.md, milestone 2). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrders_WithLines_ReturnsTheLinesAndThePrice()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();
        var lines = new[] { new { productId = ProductCatalog.ShortenTrousers.Id, quantity = 2 } };

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "Repair", workDescription = Examples.WorkDescription, lines });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.ReadOrderAsync();
        Assert.Equal(ProductCatalog.ShortenTrousers.Name, Assert.Single(order.Lines!).Description);
        Assert.Equal(2 * ProductCatalog.ShortenTrousers.Price, order.InitialAgreedPrice);
    }

    [Fact]
    public async Task PostOrders_Valid_ReturnsTheOrderNumber()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();

        // Act
        var order = await (await client.PostOrderAsync(customer.Id)).ReadOrderAsync();

        // Assert
        Assert.Equal(Examples.FirstOrderNumber, order.OrderNumber);
    }

    [Fact]
    public async Task GetOrderByNumber_ExistingNumber_ReturnsTheOrder()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var order = await client.CreateOrderAsync();

        // Act
        var response = await client.GetAsync($"/orders/number/{order.OrderNumber}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(order.Id, (await response.ReadOrderAsync()).Id);
    }

    [Fact]
    public async Task PostOrders_Reclamation_ReturnsCovered()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var earlier = await client.CreateOrderAsync();
        var lines = new[] { new { productId = ProductCatalog.ShortenTrousers.Id, quantity = 1 } };

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = earlier.CustomerId, type = "Reclamation", workDescription = Examples.WorkDescription, lines, relatedOrderId = earlier.Id });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.ReadOrderAsync();
        Assert.True(order.IsCovered);
        Assert.Equal(0m, order.OutstandingBalance);
    }

    [Fact]
    public async Task PostOrders_WithDueDate_ReturnsIt()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7);
        var lines = new[] { new { productId = ProductCatalog.BunadApron.Id, quantity = 1 } };

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "NewGarment", workDescription = Examples.WorkDescription, lines, dueDate });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(dueDate, (await response.ReadOrderAsync()).DueDate);
    }

    [Fact]
    public async Task PostOrders_NoLines_ReturnsBadRequest()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "NewGarment", workDescription = Examples.WorkDescription, lines = Array.Empty<object>() });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_InvalidLine_ReturnsBadRequest()
    {
        // Arrange: a line without a quantity
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();
        var lines = new[] { new { productId = ProductCatalog.BunadApron.Id, quantity = 0 } };

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "NewGarment", workDescription = Examples.WorkDescription, lines });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_ProductForAnotherType_ReturnsBadRequest()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();
        var lines = new[] { new { productId = ProductCatalog.BunadApron.Id, quantity = 1 } };

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "Repair", workDescription = Examples.WorkDescription, lines });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_ReclamationWithoutEarlierOrder_ReturnsBadRequest()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();
        var lines = new[] { new { productId = ProductCatalog.ShortenTrousers.Id, quantity = 1 } };

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "Reclamation", workDescription = Examples.WorkDescription, lines });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_ReclamationWithPrice_ReturnsBadRequest()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var earlier = await client.CreateOrderAsync();
        var lines = new[] { new { productId = (Guid?)null, description = Examples.ManualLineDescription, quantity = 1, unitPrice = Examples.ManualLinePrice } };

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = earlier.CustomerId, type = "Reclamation", workDescription = Examples.WorkDescription, lines, relatedOrderId = earlier.Id });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_DueDateBeforeToday_ReturnsBadRequest()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();
        var lines = new[] { new { productId = ProductCatalog.BunadApron.Id, quantity = 1 } };
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "NewGarment", workDescription = Examples.WorkDescription, lines, dueDate });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrders_UnknownProduct_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();
        var customer = await client.CreateCustomerAsync();
        var lines = new[] { new { productId = Guid.NewGuid(), quantity = 1 } };

        // Act
        var response = await client.PostAsJsonAsync("/orders", new { customerId = customer.Id, type = "NewGarment", workDescription = Examples.WorkDescription, lines });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetOrderByNumber_UnknownNumber_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();

        // Act
        var response = await client.GetAsync("/orders/number/9999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
