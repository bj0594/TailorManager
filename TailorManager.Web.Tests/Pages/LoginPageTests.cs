using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Pages.Auth;

namespace TailorManager.Web.Tests;

// Renders LoginPage with the fake auth client and the TokenStore from PageTestContext.
public class LoginPageTests : PageTestContext
{
    [Fact]
    public void LoginPage_WrongPassword_ShowsError()
    {
        // Arrange
        _auth.Succeeds = false;
        var page = Render<LoginPage>();

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.NotNull(page.Find(".error")));
    }

    [Fact]
    public void LoginPage_WorkshopUser_GoesToTheirPage()
    {
        // Arrange
        _auth.Succeeds = true;
        _tokens.Role = Roles.Workshop;
        var navigation = UseBasePath();
        var page = Render<LoginPage>();

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(BasePathNavigationManager.AppBaseUri + "workshop", navigation.Uri));
    }

    [Fact]
    public void LoginPage_FrontDeskUser_GoesToTheirPage()
    {
        // Arrange
        _auth.Succeeds = true;
        _tokens.Role = Roles.FrontDesk;
        var navigation = UseBasePath();
        var page = Render<LoginPage>();

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(BasePathNavigationManager.AppBaseUri + "front-desk", navigation.Uri));
    }

    [Fact]
    public void LoginPage_Admin_GoesToTheAdminPage()
    {
        // Arrange
        _auth.Succeeds = true;
        _tokens.Role = Roles.Admin;
        var navigation = UseBasePath();
        var page = Render<LoginPage>();

        // Act
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(BasePathNavigationManager.AppBaseUri + "admin", navigation.Uri));
    }
}
