using Bunit;
using TailorManager.Web.Components.Pages.FrontDesk;

namespace TailorManager.Web.Tests;

// Renders FrontDeskSearchPage with the fake clients from PageTestContext, so the tests need no API.
public class FrontDeskSearchPageTests : PageTestContext
{
    [Fact]
    public void FrontDeskSearchPage_AddCustomer_SendsItToTheApi()
    {
        // Arrange
        var page = Render<FrontDeskSearchPage>();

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
    public void FrontDeskSearchPage_AddCustomer_ShowsItInTheResults()
    {
        // Arrange
        var page = Render<FrontDeskSearchPage>();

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
    public void FrontDeskSearchPage_Search_ShowsOnlyMatching()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        _customers.Items.Add(TestDtos.NewCustomer(Examples.OtherCustomerName));
        var page = Render<FrontDeskSearchPage>();

        // Act
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains(Examples.CustomerName, Assert.Single(page.FindAll(".results li")).TextContent));
    }

    [Fact]
    public void FrontDeskSearchPage_Search_ShowsEachCustomersOrders()
    {
        // Arrange: one order for the customer, and one for someone else
        var customer = TestDtos.NewCustomer();
        _customers.Items.Add(customer);
        _orders.Items.Add(TestDtos.NewOrder(customer.Id));
        _orders.Items.Add(TestDtos.NewOrder(workDescription: Examples.OtherWorkDescription));
        var page = Render<FrontDeskSearchPage>();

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
    public void FrontDeskSearchPage_CreateOrder_SendsItToTheApi()
    {
        // Arrange
        var customer = TestDtos.NewCustomer();
        _customers.Items.Add(customer);
        var page = Render<FrontDeskSearchPage>();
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
    public void FrontDeskSearchPage_CreateOrder_ShowsItUnderTheCustomer()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        var page = Render<FrontDeskSearchPage>();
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
    public void FrontDeskSearchPage_CreateOrderWithEarlierOrder_SendsTheLink()
    {
        // Arrange: the customer has an earlier order
        var customer = TestDtos.NewCustomer();
        _customers.Items.Add(customer);
        var earlier = TestDtos.NewOrder(customer.Id);
        _orders.Items.Add(earlier);
        var page = Render<FrontDeskSearchPage>();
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
    public void FrontDeskSearchPage_SearchWithoutMatches_ShowsNoCustomersFound()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        var page = Render<FrontDeskSearchPage>();

        // Act
        page.Find("#search").Change(Examples.OtherCustomerName);
        page.Find("#search-button").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("No customers found", page.Find(".empty").TextContent));
    }

    [Fact]
    public void FrontDeskSearchPage_ApiDoesNotAnswer_ShowsCouldNotLoadCustomers()
    {
        // Arrange
        _customers.LoadFail = new HttpRequestException("No connection could be made.");
        var page = Render<FrontDeskSearchPage>();

        // Act
        page.Find("#search").Change(Examples.CustomerName);
        page.Find("#search-button").Click();

        // Assert
        page.WaitForAssertion(() => Assert.Contains("Could not load customers", page.Find(".error").TextContent));
    }

    [Fact]
    public void FrontDeskSearchPage_CreateOrderRejected_ShowsTheMessage()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        _orders.Fail = new HttpRequestException("The earlier order belongs to another customer.");
        var page = Render<FrontDeskSearchPage>();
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
    public void FrontDeskSearchPage_AddCustomerWithoutPhone_ShowsTheMissingField()
    {
        // Arrange
        var page = Render<FrontDeskSearchPage>();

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
    public void FrontDeskSearchPage_AddCustomerRejected_ShowsTheMessage()
    {
        // Arrange: the API says no, with its message
        _customers.Fail = new HttpRequestException("The storage is unavailable.");
        var page = Render<FrontDeskSearchPage>();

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
    public void FrontDeskSearchPage_NegativePrice_ShowsTheMessage()
    {
        // Arrange: the API says no, with its message
        _customers.Items.Add(TestDtos.NewCustomer());
        _orders.Fail = new HttpRequestException("The price cannot be negative.");
        var page = Render<FrontDeskSearchPage>();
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
    public void FrontDeskSearchPage_OrderWithoutWorkDescription_ShowsTheMessage()
    {
        // Arrange
        _customers.Items.Add(TestDtos.NewCustomer());
        var page = Render<FrontDeskSearchPage>();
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
}
