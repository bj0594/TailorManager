using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// ProductService with the fake repository, which has the fixed list from §4 (ProductCatalog).
public class ProductServiceTests
{
    private readonly ProductService _service = new(new FakeProductRepository());

    [Fact]
    public void ListProducts_ForOrderType_ReturnsOnlyThoseSortedByName()
    {
        // Act
        var products = _service.ListProducts(OrderType.NewGarment);

        // Assert
        Assert.Equal(
            new[] { ProductCatalog.BunadApron.Name, ProductCatalog.BunadShirt.Name, ProductCatalog.SewOnSilverButtons.Name, ProductCatalog.SilverButton.Name },
            products.Select(p => p.Name));
    }

    [Fact]
    public void ListProducts_WithoutType_ReturnsEveryProduct()
    {
        // Act
        var products = _service.ListProducts(null);

        // Assert
        Assert.Equal(ProductCatalog.All.Count, products.Count);
    }

    [Fact]
    public void ListHourly_Always_ReturnsOnlyTheWorkByTheHourSortedByName()
    {
        // Act
        var products = _service.ListHourly();

        // Assert
        Assert.Equal(new[] { ProductCatalog.EmbroideryByTheHour.Name, ProductCatalog.TailoringByTheHour.Name }, products.Select(p => p.Name));
    }
}
