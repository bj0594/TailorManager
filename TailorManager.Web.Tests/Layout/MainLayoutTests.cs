using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Layout;

namespace TailorManager.Web.Tests;

// The menu shows each part only its own pages (Menu: in §4).
// The TokenStore is _tokens from PageTestContext.
public class MainLayoutTests : PageTestContext
{
    [Fact]
    public void MainLayout_FrontDesk_LinksOnlyTheirPages()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert
        var links = layout.FindAll("nav a").Select(a => a.GetAttribute("href")).ToList();
        Assert.Contains("front-desk", links);
        Assert.DoesNotContain("workshop/orders", links);
    }

    [Fact]
    public void MainLayout_Workshop_LinksOnlyTheirPages()
    {
        // Arrange
        _tokens.Role = Roles.Workshop;

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert
        var links = layout.FindAll("nav a").Select(a => a.GetAttribute("href")).ToList();
        Assert.Contains("workshop", links);
        Assert.DoesNotContain("front-desk", links);
    }

    [Fact]
    public void MainLayout_FrontDesk_ShowsNewOrderNewCustomerAndLogOutWithIcons()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert: down the left side, an icon and a name per item (the logo is the way home)
        var items = layout.FindAll("nav.menu .menu-item");
        Assert.Equal(new[] { "New order", "New customer", "Log out" }, items.Select(i => i.QuerySelector(".name")!.TextContent.Trim()));
        Assert.All(items, item => Assert.NotNull(item.QuerySelector(".icon")));
    }

    [Fact]
    public void MainLayout_Workshop_ShowsOneItemPerStatusWithTheNumberOfOrders()
    {
        // Arrange: the queues from GET /orders/summary
        _tokens.Token = "token";
        _tokens.Role = Roles.Workshop;
        _orders.Summary.Add(new StatusCountDto("Submitted", 2, 1));
        _orders.Summary.Add(new StatusCountDto("InProgress", 4, 0));

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert: the logo home, and one item per status that opens its list, with the payable and covered orders together
        layout.WaitForAssertion(() =>
        {
            var submitted = layout.Find("nav.menu a[href='workshop/orders/Submitted']");
            Assert.Equal("3", submitted.QuerySelector(".count")!.TextContent);
            Assert.NotNull(submitted.QuerySelector(".icon"));
            Assert.Equal("4", layout.Find("nav.menu a[href='workshop/orders/InProgress'] .count").TextContent);
            Assert.NotNull(layout.Find("nav.menu a.logo[href='workshop']"));
        });
    }

    [Fact]
    public void MainLayout_NewCustomer_AddsTheCustomerInAWindow()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Act: the menu opens the window over the page
        layout.Find("button.new-customer").Click();
        layout.Find(".new-customer-window #name").Change(Examples.CustomerName);
        layout.Find(".new-customer-window #phone").Change(Examples.CustomerPhone);
        layout.Find(".new-customer-window #email").Change(Examples.CustomerEmail);
        layout.Find(".new-customer-window #address").Change(Examples.CustomerAddress);
        layout.Find(".new-customer-window form").Submit();

        // Assert: the customer is added, the window says so, and Close closes it
        layout.WaitForAssertion(() =>
        {
            Assert.Equal(Examples.CustomerName, Assert.Single(_customers.Items).Name);
            Assert.NotNull(layout.Find(".new-customer-window .success"));
        });
        layout.Find(".new-customer-window button.done").Click();
        Assert.Empty(layout.FindAll(".new-customer-window"));
    }

    [Fact]
    public void MainLayout_NewOrder_OpensTheWindowAndTheXClosesIt()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Act and assert: the window opens over the page
        layout.Find("button.new-order").Click();
        Assert.NotNull(layout.Find(".new-order-window"));

        // Act and assert: the X closes it
        layout.Find(".new-order-window button.close").Click();
        Assert.Empty(layout.FindAll(".new-order-window"));
    }

    [Fact]
    public void MainLayout_LoggedOut_LinksOnlyHome()
    {
        // Arrange: nobody is logged in

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert: a bar at the top with the logo home. The start page and the login page have Log in and Register themselves.
        Assert.Equal(new[] { "" }, layout.FindAll("nav a").Select(a => a.GetAttribute("href")));
    }

    [Fact]
    public void MainLayout_LoggedOutOnAPage_GoesToLogin()
    {
        // Arrange: nobody is logged in, and the address is the workshop's order list
        var navigation = UseBasePath();
        navigation.NavigateTo("workshop/orders");

        // Act
        Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert
        Assert.Equal(BasePathNavigationManager.AppBaseUri + "login", navigation.Uri);
    }

    [Fact]
    public void MainLayout_LoggedInOnAPage_StaysThere()
    {
        // Arrange: Ola is logged in, on the workshop's order list
        _tokens.Token = "token";
        _tokens.Role = Roles.Workshop;
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/workshop/orders");

        // Act
        Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert
        Assert.EndsWith("/workshop/orders", navigation.Uri);
    }

    [Theory]
    [InlineData(Roles.FrontDesk, "front-desk")]
    [InlineData(Roles.Workshop, "workshop")]
    [InlineData(Roles.Admin, "admin")]
    public void MainLayout_LoggedIn_TheLogoLeadsHomeWithoutAHomeItem(string role, string home)
    {
        // Arrange
        _tokens.Role = role;

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert: the logo is the way home, and log out is at the bottom
        Assert.Equal(home, layout.Find("nav.menu a.logo").GetAttribute("href"));
        Assert.DoesNotContain(layout.FindAll("nav.menu .menu-item .name"), n => n.TextContent.Trim() == "Home");
        Assert.NotNull(layout.Find("nav.menu button.logout"));
    }

    [Fact]
    public void MainLayout_LogOut_ForgetsTheTokenAndGoesToLogin()
    {
        // Arrange: Kari leaves the tablet at the counter
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;
        var navigation = UseBasePath();
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Act
        layout.Find("button.logout").Click();

        // Assert
        Assert.Null(_tokens.Token);
        Assert.Null(_tokens.Role);
        Assert.Equal(BasePathNavigationManager.AppBaseUri + "login", navigation.Uri);
    }

    [Fact]
    public void MainLayout_ClickMenuButton_OpensTheMenu()
    {
        // Arrange: on a phone the menu is a bar at the top with the logo and a button (app.css), and the items show when it is open
        _tokens.Role = Roles.Workshop;
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Act
        layout.Find("nav.menu button.menu-toggle").Click();

        // Assert
        Assert.Contains("open", layout.Find("nav.menu").ClassList);
        Assert.Equal("true", layout.Find("nav.menu button.menu-toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void MainLayout_ClickAQueueInTheOpenMenu_ClosesTheMenu()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.Workshop;
        _orders.Summary.Add(new StatusCountDto("Submitted", 2, 1));
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));
        layout.Find("nav.menu button.menu-toggle").Click();

        // Act
        layout.WaitForAssertion(() => Assert.NotNull(layout.Find("nav.menu a[href='workshop/orders/Submitted']")));
        layout.Find("nav.menu a[href='workshop/orders/Submitted']").Click();

        // Assert
        Assert.DoesNotContain("open", layout.Find("nav.menu").ClassList);
    }

    [Fact]
    public void MainLayout_ClickNewOrderInTheOpenMenu_ClosesTheMenuAndOpensTheWindow()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));
        layout.Find("nav.menu button.menu-toggle").Click();

        // Act
        layout.Find("button.new-order").Click();

        // Assert
        Assert.DoesNotContain("open", layout.Find("nav.menu").ClassList);
        Assert.NotNull(layout.Find(".new-order-window"));
    }

    [Fact]
    public void MainLayout_AnOrderChanged_ReadsTheNumbersAgain()
    {
        // Arrange: one submitted order, which the workshop then starts on the order page
        _tokens.Token = "token";
        _tokens.Role = Roles.Workshop;
        _orders.Summary.Add(new StatusCountDto("Submitted", 1, 0));
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));
        layout.WaitForAssertion(() => Assert.Equal("1", layout.Find("nav.menu a[href='workshop/orders/Submitted'] .count").TextContent));
        _orders.Summary.Clear();
        _orders.Summary.Add(new StatusCountDto("Submitted", 0, 0));

        // Act: the order page says that an order changed
        _orderChanges.Notify();

        // Assert
        layout.WaitForAssertion(() => Assert.Equal("0", layout.Find("nav.menu a[href='workshop/orders/Submitted'] .count").TextContent));
    }

    [Fact]
    public void MainLayout_Admin_ShowsThePartSwitch()
    {
        // Arrange: Anne is the admin
        _tokens.Token = "token";
        _tokens.Role = Roles.Admin;
        _tokens.IsAdmin = true;

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert: the three parts, with the one she is in marked
        var parts = layout.FindAll("nav.menu .part-switch button");
        Assert.Equal(new[] { "Admin", "Front desk", "Workshop" }, parts.Select(b => b.TextContent.Trim()));
        Assert.Equal("true", layout.Find(".part-switch button.admin").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void MainLayout_AdminPicksTheWorkshop_IsInTheWorkshopPart()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.Admin;
        _tokens.IsAdmin = true;
        var navigation = UseBasePath();
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Act
        layout.Find(".part-switch button.workshop").Click();

        // Assert: the workshop's menu and start page, and she is still the admin
        Assert.Equal(Roles.Workshop, _tokens.Role);
        Assert.True(_tokens.IsAdmin);
        Assert.Equal(BasePathNavigationManager.AppBaseUri + "workshop", navigation.Uri);
    }

    [Fact]
    public void MainLayout_AdminPart_LinksToTrackingAndEmployees()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.Admin;
        _tokens.IsAdmin = true;

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert
        Assert.Equal("Tracking", layout.Find("nav.menu a.menu-item[href='admin'] .name").TextContent);
        Assert.Equal("Employees", layout.Find("nav.menu a.menu-item[href='admin/employees'] .name").TextContent);
    }

    [Fact]
    public void MainLayout_FrontDesk_HasNoPartSwitch()
    {
        // Arrange: Kari is not an admin
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert
        Assert.Empty(layout.FindAll(".part-switch"));
    }

    [Fact]
    public void MainLayout_LogOut_ForgetsTheAdmin()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.Admin;
        _tokens.IsAdmin = true;
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Act
        layout.Find("button.logout").Click();

        // Assert: the next one at the tablet does not get the switch
        Assert.False(_tokens.IsAdmin);
    }

    [Fact]
    public void MainLayout_Admin_LinksToNewEmployee()
    {
        // Arrange: Anne, in the front desk part
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;
        _tokens.IsAdmin = true;

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Assert
        Assert.Equal("register", layout.Find("nav.menu a.add-employee").GetAttribute("href"));
    }

    [Fact]
    public void MainLayout_LogOut_ForgetsTheUsername()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;
        _tokens.Username = "kari@tailor.no";
        UseBasePath();
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Act
        layout.Find("button.logout").Click();

        // Assert
        Assert.Null(_tokens.Username);
    }

    [Fact]
    public void MainLayout_LogOut_ForgetsTheUserId()
    {
        // Arrange
        _tokens.Token = "token";
        _tokens.Role = Roles.FrontDesk;
        _tokens.UserId = Guid.NewGuid();
        UseBasePath();
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p>page</p>"));

        // Act
        layout.Find("button.logout").Click();

        // Assert
        Assert.Null(_tokens.UserId);
    }

    [Fact]
    public void MainLayout_LoggedOutOnAPage_ShowsNotThePage()
    {
        // Arrange: nobody is logged in, like after Log out and Back in the browser
        var navigation = UseBasePath();
        navigation.NavigateTo("workshop");

        // Act
        var layout = Render<MainLayout>(p => p.Add(l => l.Body, "<p class=\"page\">page</p>"));

        // Assert: the page is not shown on the way to the login, so it asks the API for nothing
        Assert.Empty(layout.FindAll("p.page"));
    }
}
