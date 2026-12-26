using Bunit;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Pages.Admin;

namespace TailorManager.Web.Tests;

// The admin's tracking page (milestone 4), with the fake admin client from PageTestContext.
public class AdminTrackingPageTests : PageTestContext
{
    public AdminTrackingPageTests()
    {
        _tokens.Token = "token";
        _tokens.Role = Roles.Admin;
        _tokens.IsAdmin = true;
    }

    [Fact]
    public void AdminTrackingPage_Report_ShowsTheAverageForEveryone()
    {
        // Arrange
        _admin.Report = new WorkTimeReportDto([], [], 90);

        // Act
        var page = Render<AdminTrackingPage>();

        // Assert
        page.WaitForAssertion(() => Assert.Equal("1 h 30 min", page.Find(".average .value").TextContent.Trim()));
    }
}
