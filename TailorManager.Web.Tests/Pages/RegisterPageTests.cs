using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Pages.Auth;

namespace TailorManager.Web.Tests;

// Renders RegisterPage with the fake auth client from PageTestContext.
public class RegisterPageTests : PageTestContext
{
    [Fact]
    public void RegisterPage_UsernameTaken_ShowsError()
    {
        // Arrange
        _auth.Succeeds = false;
        var page = Render<RegisterPage>();

        // Act
        FillIn(page);
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.NotNull(page.Find(".error")));
    }

    [Fact]
    public void RegisterPage_NewUser_GoesToLogin()
    {
        // Arrange
        _auth.Succeeds = true;
        var navigation = UseBasePath();
        var page = Render<RegisterPage>();

        // Act
        FillIn(page);
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(BasePathNavigationManager.AppBaseUri + "login", navigation.Uri));
    }

    [Fact]
    public void RegisterPage_ApiRejects_ShowsTheMessage()
    {
        // Arrange
        _auth.Succeeds = false;
        _auth.Error = "Unknown role: Janitor.";
        var page = Render<RegisterPage>();

        // Act
        FillIn(page);
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal("Unknown role: Janitor.", page.Find(".error").TextContent));
    }

    [Fact]
    public void RegisterPage_LoggedIn_ShowsTheNewEmployeeAndStays()
    {
        // Arrange: Anne, the admin, adds Ola, with his name and his work email
        _tokens.Token = "token";
        _tokens.Role = Roles.Admin;
        _tokens.IsAdmin = true;
        _auth.Succeeds = true;
        var page = Render<RegisterPage>();

        // Act
        page.Find("#firstName").Change("Ola");
        page.Find("#lastName").Change("Nordmann");
        page.Find("#email").Change("ola@tailor.no");
        page.Find("#password").Change("Secret-123");
        page.Find("form").Submit();

        // Assert: Anne stays logged in, and sees that Ola can log in
        page.WaitForAssertion(() => Assert.Contains("Ola Nordmann can now log in with ola@tailor.no", page.Find(".success").TextContent));
        Assert.DoesNotContain("/login", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void RegisterPage_Admin_CanPickTheAdminPart()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.Admin;
        _tokens.IsAdmin = true;

        // Act
        var page = Render<RegisterPage>();

        // Assert
        Assert.Contains(page.FindAll("#role option"), o => o.GetAttribute("value") == Roles.Admin);
    }

    [Fact]
    public void RegisterPage_FrontDesk_CannotPickTheAdminPart()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;

        // Act
        var page = Render<RegisterPage>();

        // Assert
        Assert.DoesNotContain(page.FindAll("#role option"), o => o.GetAttribute("value") == Roles.Admin);
    }

    [Fact]
    public void RegisterPage_FrontDesk_SaysOnlyTheAdminAddsEmployees()
    {
        // Arrange: Kari types the address
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;

        // Act
        var page = Render<RegisterPage>();

        // Assert
        Assert.Equal("Only the admin can add employees.", page.Find(".error").TextContent);
        Assert.Empty(page.FindAll("form"));
    }

    [Fact]
    public void RegisterPage_NotLoggedInAndClosed_ShowsTheMessageInsteadOfTheForm()
    {
        // Arrange: the shop has employees, and nobody is logged in
        _auth.RegistrationOpen = false;

        // Act
        var page = Render<RegisterPage>();

        // Assert
        Assert.Empty(page.FindAll("form"));
        Assert.Contains("Log in to register an employee.", page.Find(".error").TextContent);
    }

    [Fact]
    public void RegisterPage_EmptyField_SaysSoAndSendsNothing()
    {
        // Arrange: the API would say yes
        _auth.Succeeds = true;
        var navigation = UseBasePath();
        var page = Render<RegisterPage>();

        // Act: everything but the last name
        FillIn(page);
        page.Find("#lastName").Change("");
        page.Find("form").Submit();

        // Assert: the page stays, and says what is missing
        page.WaitForAssertion(() => Assert.Equal("Fill in every field.", page.Find(".error").TextContent));
        Assert.DoesNotContain("/login", navigation.Uri);
    }

    // The four fields, so the page sends the form to the client.
    private static void FillIn(IRenderedComponent<RegisterPage> page)
    {
        page.Find("#firstName").Change("Per");
        page.Find("#lastName").Change("Berg");
        page.Find("#email").Change("per@tailor.no");
        page.Find("#password").Change("Secret-123");
    }
}
