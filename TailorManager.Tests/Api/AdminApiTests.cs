using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// The Admin role through the API: the admin can do what FrontDesk and Workshop do, and has the admin endpoints:
// the employees (deactivate one who left, a new password) and the work times.
public class AdminApiTests : ApiTestBase
{
    // Kari's id, from the admin's list of employees.
    private static async Task<Guid> EmployeeIdAsync(HttpClient admin, string username) =>
        (await admin.GetFromJsonAsync<List<EmployeeResponse>>("/admin/employees"))!.Single(e => e.Username == username).Id;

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

    [Fact]
    public async Task GetAdminEmployees_AsAdmin_ReturnsTheEmployeesWithoutPasswords()
    {
        // Arrange
        var admin = await _factory.LogInAsAdminAsync();
        await _factory.LogInAsFrontDeskAsync();

        // Act
        var response = await admin.GetAsync("/admin/employees");

        // Assert: Anne and Kari, and no password hash in the answer
        response.EnsureSuccessStatusCode();
        var employees = await response.Content.ReadFromJsonAsync<List<EmployeeResponse>>();
        Assert.Equal(new[] { "anne", "kari" }, employees!.Select(e => e.Username).Order());
        Assert.DoesNotContain("passwordHash", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetAdminEmployees_AsFrontDesk_ReturnsForbidden()
    {
        // Arrange
        var kari = await _factory.LogInAsFrontDeskAsync();

        // Act
        var response = await kari.GetAsync("/admin/employees");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PatchEmployeeDeactivated_True_TheEmployeeCannotLogIn()
    {
        // Arrange: Kari has left the shop
        var admin = await _factory.LogInAsAdminAsync();
        await _factory.LogInAsFrontDeskAsync();
        var kariId = await EmployeeIdAsync(admin, "kari");

        // Act
        var response = await admin.PatchAsJsonAsync($"/admin/employees/{kariId}/deactivated", new { isDeactivated = true });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await _client.PostAsJsonAsync("/auth/login", ApiTestData.RegisterRequest("kari"));
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task PatchEmployeeDeactivated_Self_ReturnsConflict()
    {
        // Arrange
        var admin = await _factory.LogInAsAdminAsync();
        var anneId = await EmployeeIdAsync(admin, "anne");

        // Act: the admin tries to deactivate herself
        var response = await admin.PatchAsJsonAsync($"/admin/employees/{anneId}/deactivated", new { isDeactivated = true });

        // Assert: the shop would have no admin left to let anyone back in
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PatchEmployeeDeactivated_False_TheEmployeeCanLogInAgain()
    {
        // Arrange: Kari was deactivated, and comes back
        var admin = await _factory.LogInAsAdminAsync();
        await _factory.LogInAsFrontDeskAsync();
        var kariId = await EmployeeIdAsync(admin, "kari");
        await admin.PatchAsJsonAsync($"/admin/employees/{kariId}/deactivated", new { isDeactivated = true });

        // Act
        await admin.PatchAsJsonAsync($"/admin/employees/{kariId}/deactivated", new { isDeactivated = false });

        // Assert
        var login = await _client.PostAsJsonAsync("/auth/login", ApiTestData.RegisterRequest("kari"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task PutEmployeePassword_NewPassword_TheEmployeeLogsInWithIt()
    {
        // Arrange: Kari forgot her password
        var admin = await _factory.LogInAsAdminAsync();
        await _factory.LogInAsFrontDeskAsync();
        var kariId = await EmployeeIdAsync(admin, "kari");

        // Act
        var response = await admin.PutAsJsonAsync($"/admin/employees/{kariId}/password", new { password = "New-Secret-1" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await _client.PostAsJsonAsync("/auth/login", new { username = "kari", password = "New-Secret-1" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task GetOrders_TokenFromBeforeTheDeactivation_ReturnsUnauthorized()
    {
        // Arrange: Kari is logged in when the admin deactivates her
        var admin = await _factory.LogInAsAdminAsync();
        var kari = await _factory.LogInAsFrontDeskAsync();
        var kariId = await EmployeeIdAsync(admin, "kari");
        await admin.PatchAsJsonAsync($"/admin/employees/{kariId}/deactivated", new { isDeactivated = true });

        // Act: she goes on with the token she has
        var response = await kari.GetAsync("/orders");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAdminWorkTimes_FinishedOrder_IsInTheReport()
    {
        // Arrange: the admin makes an order, starts it and marks it ready
        var admin = await _factory.LogInAsAdminAsync();
        var order = await admin.CreateOrderAsync();
        await admin.StartWorkAsync(order.Id);
        await admin.MarkReadyForPickupAsync(order.Id);

        // Act
        var report = await admin.GetFromJsonAsync<WorkTimeReportResponse>("/admin/work-times");

        // Assert
        var finished = Assert.Single(report!.Orders);
        Assert.Equal(order.Id, finished.OrderId);
        Assert.Equal("Anne B.", Assert.Single(report.Employees).EmployeeName);
    }

    [Fact]
    public async Task PutEmployeePassword_ShortPassword_SaysHowLong()
    {
        // Arrange
        var admin = await _factory.LogInAsAdminAsync();
        await _factory.LogInAsFrontDeskAsync();
        var kariId = await EmployeeIdAsync(admin, "kari");

        // Act
        var response = await admin.PutAsJsonAsync($"/admin/employees/{kariId}/password", new { password = "Kort-12" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("The password must be at least 8 characters.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }
}
