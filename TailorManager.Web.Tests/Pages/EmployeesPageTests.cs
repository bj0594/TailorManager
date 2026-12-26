using Bunit;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Pages.Admin;

namespace TailorManager.Web.Tests;

// The admin's page for the employees (milestone 4), with the fake admin client from PageTestContext.
public class EmployeesPageTests : PageTestContext
{
    public EmployeesPageTests()
    {
        _tokens.Token = "token";
        _tokens.Role = Roles.Admin;
        _tokens.IsAdmin = true;
    }

    [Fact]
    public void EmployeesPage_Employees_ShowsOneRowEachWithThePart()
    {
        // Arrange
        _admin.Employees.Add(TestDtos.NewEmployee("Kari", Roles.FrontDesk));
        _admin.Employees.Add(TestDtos.NewEmployee("Ola", Roles.Workshop));

        // Act
        var page = Render<EmployeesPage>();

        // Assert
        page.WaitForAssertion(() =>
        {
            var rows = page.FindAll("tr.employee");
            Assert.Equal(2, rows.Count);
            Assert.Contains("Front desk", rows[0].TextContent);
            Assert.Contains("Workshop", rows[1].TextContent);
        });
    }
}
