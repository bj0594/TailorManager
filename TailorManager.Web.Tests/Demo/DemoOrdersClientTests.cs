using System.Net;
using TailorManager.Core;
using TailorManager.Web.Api;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The orders without the API, through OrderService in the demo shop. Each test logs in as the part that does the action:
// Kari at the front desk, or Ola in the workshop.
public class DemoOrdersClientTests : DemoTestBase
{
    private readonly DemoOrdersClient _client;

    public DemoOrdersClientTests()
    {
        _client = new DemoOrdersClient(_shop, _tokens);
    }

    [Fact]
    public async Task ListOrdersAsync_Status_ReturnsOnlyThose()
    {
        // Arrange
        AddOrder();
        var started = AddStartedOrder();
        LogIn(_ola);

        // Act
        var orders = await _client.ListOrdersAsync(status: "InProgress");

        // Assert
        Assert.Equal(started.Id, Assert.Single(orders).Id);
    }
}
