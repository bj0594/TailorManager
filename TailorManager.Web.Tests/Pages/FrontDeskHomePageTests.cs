using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Components.Pages.FrontDesk;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Renders FrontDeskHomePage with the fake clients from PageTestContext, so the tests need no API.
public class FrontDeskHomePageTests : PageTestContext
{
    [Fact]
    public void FrontDeskHomePage_AddCustomer_SendsItToTheApi()
    {
        // Arrange
        var page = Render<FrontDeskHomePage>();

        // Act
        page.Find("#name").Change(Examples.CustomerName);
        page.Find("#email").Change(Examples.CustomerEmail);
        page.Find("#phone").Change(Examples.CustomerPhone);
        page.Find("#address").Change(Examples.CustomerAddress);
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Single(_customers.Items));
    }

    [Fact]
    public void FrontDeskHomePage_AddCustomer_ShowsItInTheResults()
    {
        // Arrange
        var page = Render<FrontDeskHomePage>();

        // Act
        page.Find("#name").Change(Examples.CustomerName);
        page.Find("#phone").Change(Examples.CustomerPhone);
        page.Find("#email").Change(Examples.CustomerEmail);
        page.Find("#address").Change(Examples.CustomerAddress);
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains(Examples.CustomerName, page.Find(".results").TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_Search_ShowsOnlyMatching()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        _customers.Items.Add(TestDtos.NewCustomer(Examples.OtherCustomerName));
        var page = Render<FrontDeskHomePage>();

        // Act
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains(Examples.CustomerName, Assert.Single(page.FindAll(".results li")).TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_Search_ShowsEachCustomersOrders()
    {
        // Arrange: one order for the customer, and one for someone else
        var customer = TestDtos.NewCustomer();
        _customers.Items.Add(customer);
        _orders.Items.Add(TestDtos.NewOrder(customer.Id));
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription));
        var page = Render<FrontDeskHomePage>();

        // Act
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            var orders = page.Find(".results .orders").TextContent;
            Assert.Contains(Examples.WorkDescription, orders);
            Assert.DoesNotContain(Examples.OtherWorkDescription, orders);
        });
    }

    [Fact]
    public void FrontDeskHomePage_CreateOrder_SendsItToTheApi()
    {
        // Arrange
        var customer = TestDtos.NewCustomer();
        _customers.Items.Add(customer);
        var page = Render<FrontDeskHomePage>();
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Act
        page.WaitForElement(".results button.neworder").Click();
        page.Find("#type").Change("NewGarment");
        page.Find("#workDescription").Change(Examples.WorkDescription);
        page.Find("#agreedPrice").Change(Examples.AgreedPrice.ToString());
        page.Find("form.order").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(customer.Id, Assert.Single(_orders.Items).CustomerId));
    }

    [Fact]
    public void FrontDeskHomePage_CreateOrder_ShowsItUnderTheCustomer()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        var page = Render<FrontDeskHomePage>();
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Act
        page.WaitForElement(".results button.neworder").Click();
        page.Find("#workDescription").Change(Examples.WorkDescription);
        page.Find("#agreedPrice").Change(Examples.AgreedPrice.ToString());
        page.Find("form.order").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains(Examples.WorkDescription, page.Find(".results .orders").TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_CreateOrderWithEarlierOrder_SendsTheLink()
    {
        // Arrange: the customer has an earlier order
        var customer = TestDtos.NewCustomer();
        _customers.Items.Add(customer);
        var earlier = TestDtos.NewOrder(customer.Id);
        _orders.Items.Add(earlier);
        var page = Render<FrontDeskHomePage>();
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Act
        page.WaitForElement(".results button.neworder").Click();
        page.Find("#type").Change("Repair");
        page.Find("#workDescription").Change(Examples.OtherWorkDescription);
        page.Find("#agreedPrice").Change(Examples.AgreedPrice.ToString());
        page.Find("#relatedOrder").Change(earlier.Id.ToString());
        page.Find("form.order").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Equal(earlier.Id, _orders.Items.Last().RelatedOrderId));
    }

    [Fact]
    public void FrontDeskHomePage_SearchWithoutMatches_ShowsNoCustomersFound()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        var page = Render<FrontDeskHomePage>();

        // Act
        page.Find("#search").Change(Examples.OtherCustomerName);
        page.Find("#search-button").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("No customers found", page.Find(".empty").TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_ApiDoesNotAnswer_ShowsCouldNotLoadCustomers()
    {
        // Arrange
        _customers.LoadFail = new HttpRequestException("No connection could be made.");
        var page = Render<FrontDeskHomePage>();

        // Act
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("Could not load customers", page.Find(".error").TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_CreateOrderRejected_ShowsTheMessage()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        _orders.Fail = new HttpRequestException("The earlier order belongs to another customer.");
        var page = Render<FrontDeskHomePage>();
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Act
        page.WaitForElement(".results button.neworder").Click();
        page.Find("#workDescription").Change(Examples.WorkDescription);
        page.Find("#agreedPrice").Change(Examples.AgreedPrice.ToString());
        page.Find("form.order").Submit();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains("The earlier order belongs to another customer.", page.Find(".error").TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_AddCustomerWithoutPhone_ShowsTheMissingField()
    {
        // Arrange
        var page = Render<FrontDeskHomePage>();

        // Act: everything but the phone number
        page.Find("#name").Change(Examples.CustomerName);
        page.Find("#email").Change(Examples.CustomerEmail);
        page.Find("#address").Change(Examples.CustomerAddress);
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("The phone is required.", page.Find(".error").TextContent));
        Assert.Empty(_customers.Items);
    }

    [Fact]
    public void FrontDeskHomePage_AddCustomerRejected_ShowsTheMessage()
    {
        // Arrange: the API says no, with its message
        _customers.Fail = new HttpRequestException("The storage is unavailable.");
        var page = Render<FrontDeskHomePage>();

        // Act
        page.Find("#name").Change(Examples.CustomerName);
        page.Find("#phone").Change(Examples.CustomerPhone);
        page.Find("#email").Change(Examples.CustomerEmail);
        page.Find("#address").Change(Examples.CustomerAddress);
        page.Find("form").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("The storage is unavailable.", page.Find(".error").TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_NegativePrice_ShowsTheMessage()
    {
        // Arrange: the API says no, with its message
        _customers.Items.Add(TestDtos.NewCustomer());
        _orders.Fail = new HttpRequestException("The price cannot be negative.");
        var page = Render<FrontDeskHomePage>();
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Act
        page.WaitForElement(".results button.neworder").Click();
        page.Find("#workDescription").Change(Examples.WorkDescription);
        page.Find("#agreedPrice").Change("-1");
        page.Find("form.order").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("The price cannot be negative.", page.Find(".error").TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_OrderWithoutWorkDescription_ShowsTheMessage()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        var page = Render<FrontDeskHomePage>();
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Act: no work description
        page.WaitForElement(".results button.neworder").Click();
        page.Find("#agreedPrice").Change(Examples.AgreedPrice.ToString());
        page.Find("form.order").Submit();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("The work description is required.", page.Find(".error").TextContent));
        Assert.Empty(_orders.Items);
    }

    [Fact]
    public void FrontDeskHomePage_Always_ShowsTodaysFittings()
    {
        // Arrange: a fitting today, and one tomorrow
        var orderId = Guid.NewGuid();
        _orders.Fittings.Add(new FittingOverviewDto(orderId, Examples.FirstOrderNumber, Examples.CustomerName, Guid.NewGuid(), DateTimeOffset.Now, null));
        _orders.Fittings.Add(new FittingOverviewDto(Guid.NewGuid(), 1002, Examples.OtherCustomerName, Guid.NewGuid(), DateTimeOffset.Now.AddDays(1), null));

        // Act
        var page = Render<FrontDeskHomePage>();

        // Assert: today's, with a link to the order
        page.WaitForAssertion(() =>
        {
            var fitting = Assert.Single(page.FindAll(".todays-fittings li"));
            Assert.Contains(Examples.CustomerName, fitting.TextContent);
            Assert.Equal($"orders/{orderId}", fitting.QuerySelector("a")!.GetAttribute("href"));
        });
    }

    [Fact]
    public void FrontDeskHomePage_Always_ShowsTheNewestSubmittedOrdersFirst()
    {
        // Arrange: two submitted orders a day apart, and one in progress
        _orders.Items.Add(TestDtos.NewOrder() with { CreatedAt = DateTimeOffset.Now.AddDays(-1) });
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription));
        _orders.Items.Add(TestDtos.NewOrder() with { Status = "InProgress" });

        // Act
        var page = Render<FrontDeskHomePage>();

        // Assert
        page.WaitForAssertion(() =>
        {
            var orders = page.FindAll(".newest li");
            Assert.Equal(2, orders.Count);
            Assert.Contains(Examples.OtherWorkDescription, orders[0].TextContent);
        });
    }

    [Fact]
    public void FrontDeskHomePage_Always_ShowsTheOrdersReadyForPickup()
    {
        // Arrange
        _orders.Items.Add(TestDtos.NewOrder() with { Status = "ReadyForPickup", ReadyForPickupAt = DateTimeOffset.Now });
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription) with { Status = "InProgress" });

        // Act
        var page = Render<FrontDeskHomePage>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains(Examples.WorkDescription, Assert.Single(page.FindAll(".ready li")).TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_ReadyForMoreThan14Days_ShowsThemApart()
    {
        // Arrange: one ready for 15 days, and one since yesterday
        _orders.Items.Add(TestDtos.NewOrder() with { Status = "ReadyForPickup", ReadyForPickupAt = DateTimeOffset.Now.AddDays(-15) });
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription) with { Status = "ReadyForPickup", ReadyForPickupAt = DateTimeOffset.Now.AddDays(-1) });

        // Act
        var page = Render<FrontDeskHomePage>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains(Examples.WorkDescription, Assert.Single(page.FindAll(".ready-long li")).TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_OrdersDoNotLoad_ShowsCouldNotLoadOrders()
    {
        // Arrange: the API does not answer
        _orders.LoadFail = new HttpRequestException("No connection");

        // Act
        var page = Render<FrontDeskHomePage>();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("Could not load orders", page.Find(".lists-error").TextContent));
    }

    [Fact]
    public void FrontDeskHomePage_SearchOrderNumber_OpensTheOrder()
    {
        // Arrange
        var order = TestDtos.NewOrder() with { OrderNumber = Examples.FirstOrderNumber };
        _orders.Items.Add(order);
        var page = Render<FrontDeskHomePage>();

        // Act
        page.Find("#search").Change(Examples.FirstOrderNumber.ToString());
        page.Find("#search-button").Click();

        // Assert
        var navigation = Services.GetRequiredService<NavigationManager>();
        page.WaitForAssertion(() => Assert.EndsWith($"/orders/{order.Id}", navigation.Uri));
    }
}
