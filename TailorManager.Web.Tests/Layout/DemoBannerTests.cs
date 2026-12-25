using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Layout;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The banner tells a visitor of the live demo how to log in.
public class DemoBannerTests : BunitContext
{
    private readonly FakeAuthClient _auth = new();

    public DemoBannerTests()
    {
        Services.AddSingleton<IAuthClient>(_auth);
    }

    [Fact]
    public void DemoBanner_DemoOn_ShowsTheEmployees()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));

        // Act
        var banner = Render<DemoBanner>();

        // Assert
        var text = banner.Find(".demo-banner").TextContent;
        Assert.Contains("kari@tailor.no", text);
        Assert.Contains("ola@tailor.no", text);
        Assert.Contains("Demo-1234", text);
    }

    [Fact]
    public void DemoBanner_DemoOff_ShowsNothing()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(false));

        // Act
        var banner = Render<DemoBanner>();

        // Assert
        Assert.Empty(banner.FindAll(".demo-banner"));
    }

    [Fact]
    public void DemoBanner_LogInAsFrontDesk_LogsInAndGoesToTheFrontDesk()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));
        var navigation = new BasePathNavigationManager();
        Services.AddSingleton<NavigationManager>(navigation);
        _auth.Succeeds = true;
        var banner = Render<DemoBanner>();

        // Act
        banner.Find("button.front-desk").Click();

        // Assert
        Assert.Equal("kari@tailor.no", _auth.LastUsername);
        Assert.Equal("Demo-1234", _auth.LastPassword);
        Assert.Equal(BasePathNavigationManager.AppBaseUri + "front-desk", navigation.Uri);
    }

    [Fact]
    public void DemoBanner_LogInAsWorkshop_LogsInAndGoesToTheWorkshop()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));
        var navigation = new BasePathNavigationManager();
        Services.AddSingleton<NavigationManager>(navigation);
        _auth.Succeeds = true;
        var banner = Render<DemoBanner>();

        // Act
        banner.Find("button.workshop").Click();

        // Assert
        Assert.Equal("ola@tailor.no", _auth.LastUsername);
        Assert.Equal(BasePathNavigationManager.AppBaseUri + "workshop", navigation.Uri);
    }

    [Fact]
    public void DemoBanner_LoggedIn_ShowsNoLoginButtons()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));

        // Act
        var banner = Render<DemoBanner>(p => p.Add(b => b.LoggedIn, true));

        // Assert
        Assert.Single(banner.FindAll(".demo-banner"));
        Assert.Empty(banner.FindAll("button"));
    }

    [Fact]
    public void DemoBanner_LogInAsAdmin_LogsInAndGoesToTheAdminPage()
    {
        // Arrange
        Services.AddSingleton(new DemoMode(true));
        var navigation = new BasePathNavigationManager();
        Services.AddSingleton<NavigationManager>(navigation);
        _auth.Succeeds = true;
        var banner = Render<DemoBanner>();

        // Act
        banner.Find("button.admin").Click();

        // Assert
        Assert.Equal("admin@tailor.no", _auth.LastUsername);
        Assert.Equal(BasePathNavigationManager.AppBaseUri + "admin", navigation.Uri);
    }
}
