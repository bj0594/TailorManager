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

    [Fact]
    public void AdminTrackingPage_Report_ShowsOneRowPerEmployee()
    {
        // Arrange: Ola has finished two orders, in an hour on average
        _admin.Report = new WorkTimeReportDto([], [new EmployeeWorkTimeDto(Guid.NewGuid(), "Ola H.", 2, 60)], 60);

        // Act
        var page = Render<AdminTrackingPage>();

        // Assert
        page.WaitForAssertion(() =>
        {
            var cells = page.FindAll(".employees tbody tr td").Select(c => c.TextContent.Trim());
            Assert.Equal(new[] { "Ola H.", "2", "1 h" }, cells);
        });
    }

    [Fact]
    public void AdminTrackingPage_Report_LinksEachFinishedOrder()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var startedAt = DateTimeOffset.Now.AddHours(-2);
        _admin.Report = new WorkTimeReportDto([new OrderWorkTimeDto(orderId, 1001, Guid.NewGuid(), "Ola H.", startedAt, startedAt.AddMinutes(45), 45)], [], 45);

        // Act
        var page = Render<AdminTrackingPage>();

        // Assert: the order number leads to the order, and the time is next to it
        page.WaitForAssertion(() =>
        {
            var link = page.Find($".finished a[href='orders/{orderId}']");
            Assert.Equal("1001", link.TextContent.Trim());
            Assert.Contains("45 min", page.Find(".finished tbody tr").TextContent);
        });
    }

    [Fact]
    public void AdminTrackingPage_NotAdmin_ShowsNoReport()
    {
        // Arrange: Ola types the address
        _tokens.Role = Roles.Workshop;
        _tokens.IsAdmin = false;

        // Act
        var page = Render<AdminTrackingPage>();

        // Assert
        Assert.Equal("Only the admin can see this page.", page.Find(".error").TextContent);
        Assert.Empty(page.FindAll(".average"));
    }
}
