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
}
