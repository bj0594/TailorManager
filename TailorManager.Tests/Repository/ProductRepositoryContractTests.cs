using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// The same tests for every implementation of IProductRepository. Both start with the fixed list (ProductCatalog).
public abstract class ProductRepositoryContractTests
{
    protected abstract IProductRepository CreateRepository();

    [Fact]
    public void GetAll_WithOrderType_ReturnsOnlyThose()
    {
        // Arrange
        var repository = CreateRepository();

        // Act
        var found = repository.GetAll(OrderType.NewGarment);

        // Assert
        var expected = new[] { ProductCatalog.SewOnSilverButtons, ProductCatalog.BunadShirt, ProductCatalog.BunadApron, ProductCatalog.SilverButton };
        Assert.Equal(expected.Select(p => p.Id).Order(), found.Select(p => p.Id).Order());
    }
}

// The contract tests against FakeProductRepository, the list in memory the other tests use.
public class FakeProductRepositoryTests : ProductRepositoryContractTests
{
    protected override IProductRepository CreateRepository() => new FakeProductRepository();
}
