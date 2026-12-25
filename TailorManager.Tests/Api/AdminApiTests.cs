using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// The Admin role through the API: the admin can do what FrontDesk and Workshop do.
public class AdminApiTests : ApiTestBase
{
    [Fact]
    public async Task PostCustomers_AsAdmin_ReturnsCreated()
    {
        // Arrange
        var admin = await _factory.LogInAsAdminAsync();

        // Act: an action only FrontDesk had
        var response = await admin.PostAsJsonAsync("/customers", ApiTestData.NewCustomerRequest());

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PatchStart_AsAdmin_ReturnsOk()
    {
        // Arrange: the admin makes an order at the counter
        var admin = await _factory.LogInAsAdminAsync();
        var order = await admin.CreateOrderAsync();

        // Act: an action only Workshop had
        var response = await admin.StartWorkAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
