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

    [Fact]
    public void EmployeesPage_Deactivate_SendsItAndShowsDeactivated()
    {
        // Arrange: Kari has left the shop
        var kari = TestDtos.NewEmployee("Kari");
        _admin.Employees.Add(kari);
        var page = Render<EmployeesPage>();

        // Act
        page.WaitForElement("tr.employee button.deactivate").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((kari.Id, true), _admin.Deactivations);
            Assert.Equal("Deactivated", page.Find("tr.employee .state").TextContent);
        });
    }

    [Fact]
    public void EmployeesPage_LetBackIn_SendsIt()
    {
        // Arrange: Kari comes back
        var kari = TestDtos.NewEmployee("Kari") with { IsDeactivated = true };
        _admin.Employees.Add(kari);
        var page = Render<EmployeesPage>();

        // Act
        page.WaitForElement("tr.employee button.activate").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Contains((kari.Id, false), _admin.Deactivations));
    }

    [Fact]
    public void EmployeesPage_ApiSaysNo_ShowsTheMessage()
    {
        // Arrange: the admin tries to deactivate herself
        _admin.Employees.Add(TestDtos.NewEmployee("Anne", Roles.Admin));
        _admin.Fail = new HttpRequestException("You cannot deactivate yourself.");
        var page = Render<EmployeesPage>();

        // Act
        page.WaitForElement("tr.employee button.deactivate").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Equal("You cannot deactivate yourself.", page.Find(".error").TextContent));
    }

    [Fact]
    public void EmployeesPage_NewPassword_SendsItSaysSoAndClosesTheForm()
    {
        // Arrange: Kari forgot her password
        var kari = TestDtos.NewEmployee("Kari");
        _admin.Employees.Add(kari);
        var page = Render<EmployeesPage>();

        // Act: open the form on her row, and save
        page.WaitForElement("tr.employee button.show-password").Click();
        page.Find("tr.employee form.new-password input").Change("New-Secret-1");
        page.Find("tr.employee form.new-password").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((kari.Id, "New-Secret-1"), _admin.Passwords);
            Assert.Equal("Kari can now log in with the new password.", page.Find(".success").TextContent);
            Assert.Empty(page.FindAll("tr.employee form.new-password"));
        });
    }

    [Fact]
    public void EmployeesPage_NotAdmin_ShowsNoList()
    {
        // Arrange: Kari types the address
        _tokens.Role = Roles.FrontDesk;
        _tokens.IsAdmin = false;
        _admin.Employees.Add(TestDtos.NewEmployee("Kari"));

        // Act
        var page = Render<EmployeesPage>();

        // Assert
        Assert.Equal("Only the admin can see this page.", page.Find(".error").TextContent);
        Assert.Empty(page.FindAll("tr.employee"));
    }

    [Fact]
    public void EmployeesPage_OwnRow_HasNoDeactivateButton()
    {
        // Arrange: Anne is the admin who is logged in
        _tokens.Username = "anne@tailor.no";
        _admin.Employees.Add(TestDtos.NewEmployee("Anne", Roles.Admin));
        _admin.Employees.Add(TestDtos.NewEmployee("Kari"));

        // Act
        var page = Render<EmployeesPage>();

        // Assert
        page.WaitForAssertion(() =>
        {
            var rows = page.FindAll("tr.employee");
            Assert.Equal(2, rows.Count);
            Assert.Null(rows[0].QuerySelector("button.deactivate"));
            Assert.NotNull(rows[1].QuerySelector("button.deactivate"));
        });
    }

    [Fact]
    public void EmployeesPage_EachRow_HasAccessAndPasswordInTheirOwnCells()
    {
        // Arrange: Anne, without Deactivate, and Kari
        _tokens.Username = "anne@tailor.no";
        _admin.Employees.Add(TestDtos.NewEmployee("Anne", Roles.Admin));
        _admin.Employees.Add(TestDtos.NewEmployee("Kari"));

        // Act
        var page = Render<EmployeesPage>();

        // Assert: New password is in the same column on every row, also when Deactivate is not there
        page.WaitForAssertion(() => Assert.All(page.FindAll("tr.employee"), row =>
        {
            Assert.NotNull(row.QuerySelector("td.access"));
            Assert.NotNull(row.QuerySelector("td.password"));
        }));
    }
}
