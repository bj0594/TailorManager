using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// GET /products (api.md), with the fixed list in FakeProductRepository.
public class ProductsApiTests : ApiTestBase
{
    [Fact]
    public async Task GetProducts_WithOrderType_ReturnsOnlyThose()
    {
        // Arrange
        var client = await _factory.LogInAsFrontDeskAsync();

        // Act
        var response = await client.GetAsync("/products?orderType=Repair");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var products = (await response.Content.ReadFromJsonAsync<List<ProductResponse>>())!;
        Assert.Equal(ProductCatalog.All.Count(p => p.OrderTypes.Contains(OrderType.Repair)), products.Count);
        Assert.All(products, p => Assert.Contains("Repair", p.OrderTypes));
    }

    [Fact]
    public async Task GetProducts_NoToken_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/products");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetProductsHourly_Always_ReturnsTheWorkByTheHour()
    {
        // Arrange
        var client = await _factory.LogInAsWorkshopAsync();

        // Act
        var products = await client.GetFromJsonAsync<List<ProductResponse>>("/products/hourly");

        // Assert
        Assert.Equal(2, products!.Count);
        Assert.All(products, p => Assert.Equal("Hourly", p.Kind));
    }
}
