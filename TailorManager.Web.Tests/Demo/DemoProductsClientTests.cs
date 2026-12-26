using TailorManager.Core;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The products without the API: the fixed list in ProductCatalog, through ProductService.
public class DemoProductsClientTests : DemoTestBase
{
    [Fact]
    public async Task ListProductsAsync_Repair_ReturnsOnlyThose()
    {
        // Arrange
        var client = new DemoProductsClient(_shop);

        // Act
        var products = await client.ListProductsAsync("Repair");

        // Assert
        Assert.Equal(ProductCatalog.All.Count(p => p.OrderTypes.Contains(OrderType.Repair)), products.Count);
        Assert.All(products, p => Assert.Contains("Repair", p.OrderTypes));
    }

    [Fact]
    public async Task ListHourlyAsync_Always_ReturnsTheWorkByTheHour()
    {
        // Arrange
        var client = new DemoProductsClient(_shop);

        // Act
        var products = await client.ListHourlyAsync();

        // Assert
        Assert.Equal(2, products.Count);
        Assert.All(products, p => Assert.Equal("Hourly", p.Kind));
    }
}
