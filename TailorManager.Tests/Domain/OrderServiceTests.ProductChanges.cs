using TailorManager.Core;

namespace TailorManager.Tests;

// A product or service proposed during the work (§5, milestone 2). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void RequestCustomerDecision_WithProduct_ProposesTheProductsPrice()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, null, ProductCatalog.SewOnSilverButtons.Id, _app.Employee);

        // Assert
        var request = Assert.Single(result.CustomerDecisionRequests);
        Assert.Equal(ProductCatalog.SewOnSilverButtons.Id, request.ProductId);
        Assert.Equal(ProductCatalog.SewOnSilverButtons.Price, request.ProposedPriceAdjustment);
    }
}
