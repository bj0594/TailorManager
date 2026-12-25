using System.Net;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Tests AdminClient against answers the test gives it, so no API has to run.
public class AdminClientTests
{
    private readonly StubHttpMessageHandler _handler = new();
    private readonly AdminClient _client;

    public AdminClientTests()
    {
        _client = new AdminClient(_handler.CreateHttpClient(), new TokenStore { Token = "abc" });
    }

    [Fact]
    public async Task GetWorkTimesAsync_LoggedIn_ReadsTheReportWithTheToken()
    {
        // Arrange
        _handler.Respond("/admin/work-times", TestDtos.ToJson(new WorkTimeReportDto([], [], 90)));

        // Act
        var report = await _client.GetWorkTimesAsync();

        // Assert
        Assert.Equal(90, report.AverageMinutes);
        var request = _handler.AssertSent(HttpMethod.Get, "/admin/work-times");
        Assert.Equal("Bearer abc", request.Headers.Authorization?.ToString());
    }

    [Fact]
    public async Task ListEmployeesAsync_Always_ReadsTheEmployees()
    {
        // Arrange
        var kari = new EmployeeDto(Guid.NewGuid(), "kari@tailor.no", "Kari", "Nordmann", Roles.FrontDesk, false);
        _handler.Respond("/admin/employees", TestDtos.ToJson(new[] { kari }));

        // Act
        var employees = await _client.ListEmployeesAsync();

        // Assert
        Assert.Equal("kari@tailor.no", Assert.Single(employees).Username);
    }

    [Fact]
    public async Task SetDeactivatedAsync_True_SendsPatchWithTheValue()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/admin/employees/{id}/deactivated", "{}");

        // Act
        await _client.SetDeactivatedAsync(id, true);

        // Assert
        _handler.AssertSent(HttpMethod.Patch, $"/admin/employees/{id}/deactivated");
        Assert.Contains("\"isDeactivated\":true", _handler.Bodies.Single());
    }

    [Fact]
    public async Task SetDeactivatedAsync_ApiAnswers409_ThrowsWithTheMessage()
    {
        // Arrange: the admin tries to deactivate herself
        var id = Guid.NewGuid();
        _handler.Respond($"/admin/employees/{id}/deactivated", "\"You cannot deactivate yourself.\"", HttpStatusCode.Conflict);

        // Act + Assert
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => _client.SetDeactivatedAsync(id, true));
        Assert.Equal("You cannot deactivate yourself.", error.Message);
    }

    [Fact]
    public async Task SetPasswordAsync_NewPassword_SendsPut()
    {
        // Arrange
        var id = Guid.NewGuid();
        _handler.Respond($"/admin/employees/{id}/password", "{}");

        // Act
        await _client.SetPasswordAsync(id, "New-Secret-1");

        // Assert
        _handler.AssertSent(HttpMethod.Put, $"/admin/employees/{id}/password");
        Assert.Contains("New-Secret-1", _handler.Bodies.Single());
    }
}
