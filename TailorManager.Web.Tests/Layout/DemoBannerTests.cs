using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Components.Layout;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The banner tells a visitor of the live demo how to log in.
public class DemoBannerTests : BunitContext
{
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
}
