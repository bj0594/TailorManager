using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Tests the real client against answers the test gives it, so no API has to run.
public class ProductsClientTests
{
    private readonly StubHttpMessageHandler _handler = new();
    private readonly ProductsClient _client;

    public ProductsClientTests()
    {
        _client = new ProductsClient(_handler.CreateHttpClient(), new TokenStore());
    }

    [Fact]
    public async Task ListProductsAsync_WithOrderType_GetsThoseProducts()
    {
        // Arrange
        var product = new ProductDto(Guid.NewGuid(), "Shorten trousers", "Service", 450m, ["Repair", "Reclamation"]);
        _handler.Respond("/products", TestDtos.ToJson(new[] { product }));

        // Act
        var result = await _client.ListProductsAsync("Repair");

        // Assert
        var request = _handler.AssertSent(HttpMethod.Get, "/products");
        Assert.Equal("?orderType=Repair", request.RequestUri!.Query);
        Assert.Equal("Shorten trousers", Assert.Single(result).Name);
    }

    [Fact]
    public async Task ListHourlyAsync_Always_GetsTheWorkByTheHour()
    {
        // Arrange
        var hourly = new ProductDto(Guid.NewGuid(), "Tailoring work, per hour", "Hourly", 800m, []);
        _handler.Respond("/products/hourly", TestDtos.ToJson(new[] { hourly }));

        // Act
        var result = await _client.ListHourlyAsync();

        // Assert
        Assert.Equal("Tailoring work, per hour", Assert.Single(result).Name);
    }
}
