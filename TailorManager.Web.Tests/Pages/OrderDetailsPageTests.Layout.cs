using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// The order page's layout in milestone 2 (§5, The order page): the top, the column to the right, and the action menu.
// RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_Top_ShowsTheNumberTheDescriptionTheBalanceAndTheLines()
    {
        // Arrange: order 1001 with a service and a manual line
        var order = TestDtos.NewOrder() with
        {
            OrderNumber = Examples.FirstOrderNumber,
            Lines =
            [
                new OrderLineDto(Guid.NewGuid(), Guid.NewGuid(), "Shorten trousers", 1, 450m, 450m),
                new OrderLineDto(Guid.NewGuid(), null, Examples.ManualLineDescription, 1, Examples.ManualLinePrice, Examples.ManualLinePrice)
            ]
        };

        // Act
        var page = RenderOrder(order);

        // Assert
        Assert.Contains("1001", page.Find(".order-number").TextContent);
        Assert.Contains(Examples.WorkDescription, page.Find("h1").TextContent);
        Assert.Contains("450", page.Find(".outstanding-balance").TextContent);
        var lines = page.FindAll(".lines tr.line");
        Assert.Equal(2, lines.Count);
        Assert.Contains("Shorten trousers", lines[0].TextContent);
        Assert.Contains("450", lines[0].TextContent);
    }
}
