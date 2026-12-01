using TailorManager.Core;

namespace TailorManager.Tests;

// The order lines (§4, milestone 2): products from the list, manual lines, and reclamations. The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void AddOrder_ProductLine_TakesTheProductsNameAndPrice()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var lines = new[] { new NewOrderLine(ProductCatalog.ShortenTrousers.Id, null, 2, null) };

        // Act
        var order = _service.AddOrder(customer.Id, OrderType.Repair, Examples.WorkDescription, lines, null, null, _app.Employee);

        // Assert
        var line = Assert.Single(order.Lines);
        Assert.Equal(ProductCatalog.ShortenTrousers.Name, line.Description);
        Assert.Equal(ProductCatalog.ShortenTrousers.Price, line.UnitPrice);
        Assert.Equal(2 * ProductCatalog.ShortenTrousers.Price, order.InitialAgreedPrice);
    }

    [Fact]
    public void AddOrder_ManualLine_KeepsItsDescriptionAndPrice()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var lines = new[] { new NewOrderLine(null, Examples.ManualLineDescription, 1, Examples.ManualLinePrice) };

        // Act
        var order = _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, lines, null, null, _app.Employee);

        // Assert
        var line = Assert.Single(order.Lines);
        Assert.Null(line.ProductId);
        Assert.Equal(Examples.ManualLineDescription, line.Description);
        Assert.Equal(Examples.ManualLinePrice, order.InitialAgreedPrice);
    }

    [Fact]
    public void AddOrder_TwoOrders_GetTheNextNumbersFrom1001()
    {
        // Act
        var first = _app.AddOrder();
        var second = _app.AddOrder();

        // Assert
        Assert.Equal(Examples.FirstOrderNumber, first.OrderNumber);
        Assert.Equal(Examples.FirstOrderNumber + 1, second.OrderNumber);
    }

    [Fact]
    public void GetOrderByNumber_ExistingNumber_ReturnsThatOrder()
    {
        // Arrange
        _app.AddOrder(workDescription: Examples.OtherWorkDescription);
        var order = _app.AddOrder();

        // Act
        var found = _service.GetOrderByNumber(order.OrderNumber);

        // Assert
        Assert.Equal(order.Id, found.Id);
    }

    [Fact]
    public void AddOrder_Reclamation_GetsPriceZeroAndIsCovered()
    {
        // Arrange: a reclamation of an earlier order
        var earlier = _app.AddOrder();
        var lines = new[] { new NewOrderLine(ProductCatalog.ShortenTrousers.Id, null, 1, null) };

        // Act
        var order = _service.AddOrder(earlier.CustomerId, OrderType.Reclamation, Examples.WorkDescription, lines, earlier.Id, null, _app.Employee);

        // Assert
        Assert.Equal(0m, Assert.Single(order.Lines).UnitPrice);
        Assert.True(order.IsCovered);
    }

    [Fact]
    public void AddOrder_WithDueDate_StoresIt()
    {
        // Arrange: one week after the order is created (§4)
        var customer = _app.AddCustomer();
        var dueDate = DateOnly.FromDateTime(_app.Clock.Now.UtcDateTime).AddDays(7);

        // Act
        var order = _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(), null, dueDate, _app.Employee);

        // Assert
        Assert.Equal(dueDate, _service.GetOrder(order.Id).DueDate);
        Assert.Null(_app.AddOrder().DueDate);
    }

    [Fact]
    public void AddOrder_NoLines_ThrowsArgumentException()
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, [], null, null, _app.Employee));
        Assert.Equal("Add at least one line.", error.Message);
    }

    [Theory]
    [InlineData("no quantity", "The quantity must be at least 1.")]
    [InlineData("no description", "A manual line needs a description and a price.")]
    [InlineData("no price", "A manual line needs a description and a price.")]
    [InlineData("negative price", "The price cannot be negative.")]
    public void AddOrder_InvalidLine_ThrowsArgumentException(string problem, string message)
    {
        // Arrange
        var customer = _app.AddCustomer();
        var line = problem switch
        {
            "no quantity" => new NewOrderLine(ProductCatalog.BunadApron.Id, null, 0, null),
            "no description" => new NewOrderLine(null, null, 1, Examples.ManualLinePrice),
            "no price" => new NewOrderLine(null, Examples.ManualLineDescription, 1, null),
            _ => new NewOrderLine(null, Examples.ManualLineDescription, 1, -1m)
        };

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, [line], null, null, _app.Employee));
        Assert.Equal(message, error.Message);
    }

    [Fact]
    public void AddOrder_ProductForAnotherType_ThrowsArgumentException()
    {
        // Arrange: a bunad apron is only for new garments
        var customer = _app.AddCustomer();
        var lines = new[] { new NewOrderLine(ProductCatalog.BunadApron.Id, null, 1, null) };

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.AddOrder(customer.Id, OrderType.Repair, Examples.WorkDescription, lines, null, null, _app.Employee));
        Assert.Equal("Bunad apron is not for Repair orders.", error.Message);
    }

    [Fact]
    public void AddOrder_ReclamationWithoutEarlierOrder_ThrowsArgumentException()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var lines = new[] { new NewOrderLine(ProductCatalog.ShortenTrousers.Id, null, 1, null) };

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.AddOrder(customer.Id, OrderType.Reclamation, Examples.WorkDescription, lines, null, null, _app.Employee));
        Assert.Equal("A reclamation needs the earlier order.", error.Message);
    }

    [Fact]
    public void AddOrder_ReclamationWithPrice_ThrowsArgumentException()
    {
        // Arrange: a manual line with a price on a reclamation
        var earlier = _app.AddOrder();
        var lines = new[] { new NewOrderLine(null, Examples.ManualLineDescription, 1, Examples.ManualLinePrice) };

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.AddOrder(earlier.CustomerId, OrderType.Reclamation, Examples.WorkDescription, lines, earlier.Id, null, _app.Employee));
        Assert.Equal("A reclamation is covered: a manual line cannot have a price.", error.Message);
    }

    [Fact]
    public void AddOrder_DueDateBeforeToday_ThrowsArgumentException()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var yesterday = DateOnly.FromDateTime(_app.Clock.Now.UtcDateTime).AddDays(-1);

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(), null, yesterday, _app.Employee));
        Assert.Equal("The due date has passed.", error.Message);
    }

    [Fact]
    public void AddOrder_UnknownProduct_ThrowsProductNotFoundException()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var lines = new[] { new NewOrderLine(Guid.NewGuid(), null, 1, null) };

        // Act + Assert
        Assert.Throws<ProductNotFoundException>(() =>
            _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, lines, null, null, _app.Employee));
        Assert.Empty(_service.ListOrders());
    }

    [Fact]
    public void GetOrderByNumber_UnknownNumber_ThrowsOrderNotFoundException()
    {
        // Arrange
        _app.AddOrder();

        // Act + Assert
        Assert.Throws<OrderNotFoundException>(() => _service.GetOrderByNumber(9999));
    }
}
