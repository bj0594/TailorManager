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

    [Fact]
    public void RecordCustomerDecision_ApprovedWithProduct_AddsTheLine()
    {
        // Arrange: a request with a product, and the customer's written answer
        var order = _app.AddOrderInProgress();
        _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, null, ProductCatalog.SewOnSilverButtons.Id, _app.Employee);
        var requestId = _service.GetOrder(order.Id).CustomerDecisionRequests.Single().Id;
        var responseId = _app.AddCustomerResponse(order.Id);

        // Act
        var result = _service.RecordCustomerDecision(order.Id, requestId, responseId, true, _app.Employee);

        // Assert: a new line instead of a price adjustment
        var line = Assert.Single(result.Lines, l => l.DecisionRequestId == requestId);
        Assert.Equal(ProductCatalog.SewOnSilverButtons.Name, line.Description);
        Assert.Empty(result.ApprovedPriceAdjustments);
        Assert.Equal(Examples.AgreedPrice + ProductCatalog.SewOnSilverButtons.Price, result.CurrentAgreedPrice);
        Assert.Single(result.History, h => h.Type == ActivityType.LineAdded);
    }

    [Fact]
    public void RecordCustomerDecision_ApprovedProductOnReclamation_MakesItPayable()
    {
        // Arrange: a reclamation in progress, with a paid product proposed
        var earlier = _app.AddOrder();
        var lines = new[] { new NewOrderLine(ProductCatalog.ShortenTrousers.Id, null, 1, null) };
        var reclamation = _service.AddOrder(earlier.CustomerId, OrderType.Reclamation, Examples.WorkDescription, lines, earlier.Id, null, _app.Employee);
        _service.StartOrder(reclamation.Id, _app.Employee);
        _service.RequestCustomerDecision(reclamation.Id, Examples.ProposedWorkChange, null, ProductCatalog.SewOnSilverButtons.Id, _app.Employee);
        var requestId = _service.GetOrder(reclamation.Id).CustomerDecisionRequests.Single().Id;
        var responseId = _app.AddCustomerResponse(reclamation.Id);

        // Act
        var result = _service.RecordCustomerDecision(reclamation.Id, requestId, responseId, true, _app.Employee);

        // Assert
        Assert.False(result.IsCovered);
        Assert.Equal(ProductCatalog.SewOnSilverButtons.Price, result.OutstandingBalance);
    }

    [Fact]
    public void RequestCustomerDecision_ProductAndPrice_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, ProductCatalog.SewOnSilverButtons.Id, _app.Employee));
        Assert.Equal("A product has its own price: leave the price out.", error.Message);
    }

    [Fact]
    public void RequestCustomerDecision_UnknownProduct_ThrowsProductNotFoundException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act + Assert
        Assert.Throws<ProductNotFoundException>(() =>
            _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, null, Guid.NewGuid(), _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).CustomerDecisionRequests);
    }
}
