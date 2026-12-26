using Bunit;
using TailorManager.Web.Components.Pages;

namespace TailorManager.Web.Tests;

// The start page says what the site is, and links on to the login. Register is only there while the shop has no
// employees (GET /auth/registration): after that, the admin adds them. The fake auth client is from PageTestContext.
public class HomeTests : PageTestContext
{
    [Fact]
    public void Home_RegistrationOpen_ShowsTheSiteNameAndBothLinks()
    {
        // Arrange: a new shop
        _auth.RegistrationOpen = true;

        // Act
        var page = Render<Home>();

        // Assert
        Assert.Equal("Tailor Manager", page.Find("h1").TextContent);
        Assert.NotNull(page.Find("a[href='login']"));
        Assert.NotNull(page.Find("a[href='register']"));
    }

    [Fact]
    public void Home_RegistrationClosed_HasNoRegisterLink()
    {
        // Arrange: the shop has employees
        _auth.RegistrationOpen = false;

        // Act
        var page = Render<Home>();

        // Assert
        Assert.NotNull(page.Find("a[href='login']"));
        Assert.Empty(page.FindAll("a[href='register']"));
    }
}
