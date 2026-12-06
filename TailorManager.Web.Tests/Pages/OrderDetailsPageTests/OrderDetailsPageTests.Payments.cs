using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// PaymentForm and the Deliver button on the order page. RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_SubmitPayment_SendsItToTheApi()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with
        {
            Status = "ReadyForPickup",
            OutstandingBalance = Examples.PaymentAmount
        };
        var page = RenderOrder(order);

        // Act
        page.Find("form.payment input.amount").Change(Examples.PaymentAmount.ToString());
        page.Find("form.payment input.reference").Change(Examples.TransactionReference);
        page.Find("form.payment").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, Examples.PaymentAmount, Examples.TransactionReference), _orders.Payments);
            Assert.Contains("Delivered", page.Find(".status").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_FreeOrder_ShowsZeroOutstandingBalance()
    {
        // Arrange
        var order = TestDtos.NewOrder() with
        {
            OutstandingBalance = 0m
        };

        var page = RenderOrder(order);

        // Assert
        Assert.Contains(
            "Outstanding balance: 0",
            page.Find(".outstanding-balance").TextContent);
    }

    [Fact]
    public void OrderDetailsPage_ClickDeliver_SendsItToTheApi()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with { Status = "ReadyForPickup", OutstandingBalance = 0m };
        var page = RenderOrder(order);

        // Act
        page.Find("button.deliver").Click();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(order.Id, _orders.DeliveredIds);
            Assert.Contains("Delivered", page.Find(".status").TextContent);
        });
    }

    // Milestone 2: the payment form is only in the menu when the order is ready for pickup,
    // so a payment before that cannot be sent (the API still answers 409 if it is).
    [Fact]
    public void OrderDetailsPage_PaymentBeforeReady_HasNoPaymentForm()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with { Status = "InProgress" };

        // Act
        var page = RenderOrder(order);

        // Assert
        Assert.Empty(page.FindAll("form.payment"));
    }

    [Fact]
    public void OrderDetailsPage_WrongAmount_ShowsNotTheOutstandingBalance()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with { Status = "ReadyForPickup" };
        _orders.Fail = new HttpRequestException("The amount is not the outstanding balance.");
        var page = RenderOrder(order);

        // Act
        page.Find("form.payment input.amount").Change(Examples.PaymentAmount.ToString());
        page.Find("form.payment input.reference").Change(Examples.TransactionReference);
        page.Find("form.payment").Submit();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains("The amount is not the outstanding balance.", page.Find(".error").TextContent));
    }

    [Fact]
    public void OrderDetailsPage_DeliverWithBalance_ShowsRegisterThePaymentFirst()
    {
        // Arrange
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with { Status = "ReadyForPickup" };
        _orders.Fail = new HttpRequestException("Register the payment first.");
        var page = RenderOrder(order);

        // Act
        page.Find("button.deliver").Click();

        // Assert
        page.WaitForAssertion(() =>
            Assert.Contains("Register the payment first.", page.Find(".error").TextContent));
    }
}
