using TailorManager.Core;
using TailorManager.Web.Api;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The live demo starts like the API's demo data: Kari, Ola and the admin, and four customers with an order each.
public class DemoDataTests
{
    private readonly DemoShop _shop = new();

    [Theory]
    [InlineData("kari@tailor.no")]
    [InlineData("ola@tailor.no")]
    [InlineData("admin@tailor.no")]
    public async Task Fill_DemoEmployee_CanLogIn(string email)
    {
        // Arrange
        DemoData.Fill(_shop);
        var auth = new DemoAuthClient(_shop, new TokenStore());

        // Act
        var loggedIn = await auth.LoginAsync(email, "Demo-1234");

        // Assert
        Assert.True(loggedIn);
    }

    [Fact]
    public void Fill_Orders_OneInEachPartOfTheFlow()
    {
        // Act
        DemoData.Fill(_shop);

        // Assert
        var orders = _shop.Orders.ListOrders();
        Assert.Equal(5, orders.Count);
        Assert.Contains(orders, o => o.Status == OrderStatus.WaitingForFitting);
        Assert.Contains(orders, o => o.Status == OrderStatus.InProgress);
        Assert.Contains(orders, o => o.Status == OrderStatus.ReadyForPickup);
        Assert.Contains(orders, o => o.Status == OrderStatus.Submitted);
        Assert.Contains(orders, o => o.Status == OrderStatus.Delivered);
    }

    [Fact]
    public void Fill_FinishedOrders_GiveWorkTimesForOla()
    {
        // Act
        DemoData.Fill(_shop);

        // Assert: the tracking page has something to show
        var report = _shop.Orders.GetWorkTimes();
        var ola = Assert.Single(report.Employees);
        Assert.Equal("Ola H.", ola.EmployeeName);
        Assert.Equal(2, ola.Orders);
        Assert.True(ola.AverageMinutes > 60);
    }

    [Fact]
    public void Fill_Bunad_HasATimerThatRuns()
    {
        // Act
        DemoData.Fill(_shop);

        // Assert: Ola started it 50 minutes ago, so Stop asks the customer about three quarters
        var timer = _shop.Orders.ListOrders().SelectMany(o => o.Timers).Single();
        Assert.True(timer.IsRunning);
        Assert.Equal(ProductCatalog.TailoringByTheHour.Id, timer.ProductId);
    }

    [Fact]
    public void Fill_FinishedOrders_StartInTheWorkingDay()
    {
        // Act
        DemoData.Fill(_shop);

        // Assert: the times on the tracking page are in the working day here, whenever the demo is opened
        var orders = _shop.Orders.GetWorkTimes().Orders;
        var repair = orders.Single(o => o.OrderNumber == 1002).StartedAt.LocalDateTime;
        var zipper = orders.Single(o => o.OrderNumber == 1004).StartedAt.LocalDateTime;
        Assert.Equal((9, 30), (repair.Hour, repair.Minute));
        Assert.Equal((10, 15), (zipper.Hour, zipper.Minute));
    }

    [Fact]
    public void Fill_TodaysFittings_HasIngridsDress()
    {
        // Act
        DemoData.Fill(_shop);

        // Assert: what the front desk asks for (FrontDeskHomePage, from midnight to midnight here)
        var today = new DateTimeOffset(DateTime.Today);
        var fitting = Assert.Single(_shop.Orders.ListFittings(today, today.AddDays(1)));
        Assert.Equal("Ingrid Berg", fitting.CustomerName);
    }
}
