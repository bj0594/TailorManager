using System.Net;
using TailorManager.Core;
using TailorManager.Web.Demo;
using Roles = TailorManager.Web.Api.Roles;

namespace TailorManager.Web.Tests;

// The admin pages without the API, through the demo shop. Anne is the admin, and logs in for each test.
public class DemoAdminClientTests : DemoTestBase
{
    private readonly User _anne = new() { Id = Guid.NewGuid(), Username = "admin@tailor.no", FirstName = "Anne", LastName = "Berg", Role = Roles.Admin };
    private readonly DemoAdminClient _client;

    public DemoAdminClientTests()
    {
        _shop.Users.Add(_anne);
        _client = new DemoAdminClient(_shop, _tokens);
        LogIn(_anne);
    }

    [Fact]
    public async Task GetWorkTimesAsync_FinishedOrder_IsInTheReport()
    {
        // Arrange: Ola starts an order and marks it ready
        var order = AddStartedOrder();
        _shop.Orders.MarkReadyForPickup(order.Id, _ola);

        // Act
        var report = await _client.GetWorkTimesAsync();

        // Assert
        Assert.Equal("Ola H.", Assert.Single(report.Orders).EmployeeName);
    }

    [Fact]
    public async Task ListEmployeesAsync_Always_ReturnsEveryEmployeeSortedByName()
    {
        // Act
        var employees = await _client.ListEmployeesAsync();

        // Assert: Anne, Kari and Ola
        Assert.Equal(new[] { "Anne", "Kari", "Ola" }, employees.Select(e => e.FirstName));
    }

    [Fact]
    public async Task SetDeactivatedAsync_Employee_IsDeactivated()
    {
        // Act: Kari has left
        await _client.SetDeactivatedAsync(_kari.Id, true);

        // Assert
        Assert.True(_kari.IsDeactivated);
    }

    [Fact]
    public async Task SetDeactivatedAsync_Self_Throws409()
    {
        // Act + Assert: Anne cannot shut herself out
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => _client.SetDeactivatedAsync(_anne.Id, true));
        Assert.Equal(HttpStatusCode.Conflict, error.StatusCode);
    }

    [Fact]
    public async Task SetPasswordAsync_NewPassword_KariLogsInWithIt()
    {
        // Act
        await _client.SetPasswordAsync(_kari.Id, "New-Secret-1");

        // Assert
        Assert.True(await new DemoAuthClient(_shop, new()).LoginAsync(_kari.Username, "New-Secret-1"));
    }

    [Fact]
    public async Task SetPasswordAsync_ShortPassword_SaysHowLong()
    {
        // Act
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => _client.SetPasswordAsync(_kari.Id, "Kort-12"));

        // Assert: like the API's 400
        Assert.Equal("The password must be at least 8 characters.", ex.Message);
    }
}
