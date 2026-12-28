using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Web.Api;
using TailorManager.Web.Components.Orders;

namespace TailorManager.Web.Tests;

// The window that creates an order one step at a time (§3, Create an order; §5, The new order window).
// The helpers at the bottom fill in a step and click Next, so a test goes straight to the step it checks.
public class NewOrderWindowTests : PageTestContext
{
    // The signature pad is JavaScript (wwwroot/signature.js). The calls the tests do not set up answer null.
    public NewOrderWindowTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    [Fact]
    public void NewOrderWindow_TypeNotChosen_ShowsTheEightStepsAndNextIsDisabled()
    {
        // Act
        var window = Render<NewOrderWindow>();

        // Assert: the steps, and Next only when the type is chosen
        Assert.Equal(8, window.FindAll(".steps li").Count);
        Assert.True(window.Find("button.next").HasAttribute("disabled"));
        window.Find("#type").Change("Repair");
        Assert.False(window.Find("button.next").HasAttribute("disabled"));
    }

    [Fact]
    public void NewOrderWindow_ProductStep_ShowsOnlyTheProductsForTheType()
    {
        // Arrange: a service for repairs, and a product only for new garments
        _products.Items.Add(TestDtos.ShortenTrousers());
        _products.Items.Add(TestDtos.BunadApron());
        var window = Render<NewOrderWindow>();

        // Act
        ChooseType(window, "Repair");
        ChooseCustomer(window);

        // Assert
        Assert.Contains("Shorten trousers", Assert.Single(window.FindAll("ul.products li")).TextContent);
    }

    [Fact]
    public void NewOrderWindow_ManualLine_IsAddedAndTheStepCanGoOn()
    {
        // Arrange
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);
        Assert.True(window.Find("button.next").HasAttribute("disabled"));

        // Act
        AddManualLine(window);

        // Assert
        Assert.Contains(Examples.ManualLineDescription, Assert.Single(window.FindAll("ul.lines li")).TextContent);
        Assert.False(window.Find("button.next").HasAttribute("disabled"));
    }

    [Fact]
    public void NewOrderWindow_ReclamationWithoutEarlierOrder_CannotGoOn()
    {
        // Arrange: a reclamation for Anna, who has an earlier order
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Reclamation");
        var customer = ChooseCustomer(window);
        var earlier = TestDtos.NewOrder(customer.Id) with { Status = "Delivered", OrderNumber = Examples.FirstOrderNumber };
        _orders.Items.Add(earlier);
        AddProduct(window);
        Describe(window);

        // Assert: Next only when the earlier order is chosen
        Assert.True(window.Find("button.next").HasAttribute("disabled"));
        window.Find("#relatedOrder").Change(earlier.Id.ToString());
        Assert.False(window.Find("button.next").HasAttribute("disabled"));
    }

    [Fact]
    public void NewOrderWindow_Summary_ShowsTheLinesTheTotalAndPayable()
    {
        // Arrange: a repair with Shorten trousers (450) and a manual line (200)
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);
        window.Find("button.add-product").Click();
        AddManualLine(window);
        Next(window);
        Describe(window);
        Next(window);

        // Act
        SkipInspectionFee(window);

        // Assert
        Assert.Equal(2, window.FindAll(".summary .summary-line").Count);
        Assert.Contains("650", window.Find(".summary .total").TextContent);
        Assert.Contains("Payable", window.Find(".summary .payment").TextContent);
    }

    [Fact]
    public void NewOrderWindow_ReclamationSummary_ShowsCoveredAndZero()
    {
        // Arrange: a reclamation of order 1001, with Shorten trousers
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Reclamation");
        var customer = ChooseCustomer(window);
        var earlier = TestDtos.NewOrder(customer.Id) with { Status = "Delivered" };
        _orders.Items.Add(earlier);
        AddProduct(window);
        Describe(window);
        window.Find("#relatedOrder").Change(earlier.Id.ToString());
        Next(window);

        // Act
        SkipInspectionFee(window);

        // Assert
        Assert.Contains("0 kr", window.Find(".summary .total").TextContent);
        Assert.Contains("Covered", window.Find(".summary .payment").TextContent);
    }

    [Fact]
    public void NewOrderWindow_ClickX_ClosesWithoutCreatingAnything()
    {
        // Arrange: halfway through
        var closed = false;
        var window = Render<NewOrderWindow>(p => p.Add(x => x.OnClose, () => closed = true));
        ChooseType(window, "Repair");

        // Act
        window.Find("button.close").Click();

        // Assert
        Assert.True(closed);
        Assert.Empty(_orders.Items);
    }

    [Fact]
    public void NewOrderWindow_NewCustomerInTheCustomerStep_ChoosesThem()
    {
        // Arrange
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");

        // Act: the customer form in the step
        window.Find("button.add-customer").Click();
        window.Find("#name").Change(Examples.CustomerName);
        window.Find("#phone").Change(Examples.CustomerPhone);
        window.Find("#email").Change(Examples.CustomerEmail);
        window.Find("#address").Change(Examples.CustomerAddress);
        window.Find("form").Submit();

        // Assert: the new customer is chosen, and the step can go on
        window.WaitForAssertion(() =>
        {
            Assert.Single(_customers.Items);
            Assert.Contains(Examples.CustomerName, window.Find(".chosen-customer").TextContent);
            Assert.False(window.Find("button.next").HasAttribute("disabled"));
        });
    }

    [Fact]
    public void NewOrderWindow_ApiSaysNo_ShowsTheMessageOnTheStep()
    {
        // Arrange: the API answers 409 with its message
        JSInterop.Setup<string>("signaturePad.toPngBase64", "signature-pad").SetResult(Examples.SignaturePng);
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);
        AddProduct(window);
        Describe(window);
        Next(window);
        SkipInspectionFee(window);
        Next(window);
        _orders.Fail = new HttpRequestException("The earlier order belongs to another customer.");

        // Act
        window.Find("button.sign").Click();

        // Assert: the message, and the window stays on the signature step, with the summary
        window.WaitForAssertion(() =>
        {
            Assert.Contains("The earlier order belongs to another customer.", window.Find(".error").TextContent);
            Assert.NotNull(window.Find(".summary"));
        });
    }

    [Fact]
    public void NewOrderWindow_NegativeManualPrice_ShowsTheMessage()
    {
        // Arrange
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);

        // Act
        window.Find("#line-description").Change(Examples.ManualLineDescription);
        window.Find("#line-price").Change("-1");
        window.Find("button.add-line").Click();

        // Assert
        Assert.Contains("The price cannot be negative.", window.Find(".error").TextContent);
        Assert.Empty(window.FindAll("ul.lines li"));
    }

    [Fact]
    public void NewOrderWindow_NoWorkDescription_CannotGoOn()
    {
        // Arrange
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);

        // Act: the description step, with nothing written
        AddProduct(window);

        // Assert
        Assert.True(window.Find("button.next").HasAttribute("disabled"));
    }

    [Fact]
    public void NewOrderWindow_DueDateHasPassed_SaysSoAndCannotGoOn()
    {
        // Arrange
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);
        AddProduct(window);

        // Act: yesterday as the due date
        window.Find("#workDescription").Change(Examples.WorkDescription);
        window.Find("#dueDate").Change(DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"));

        // Assert: the step says so now, not after the signature
        Assert.True(window.Find("button.next").HasAttribute("disabled"));
        Assert.Equal("The due date has passed.", window.Find(".due-date-error").TextContent);
    }

    [Fact]
    public void NewOrderWindow_Summary_ShowsTheCustomerTheTypeTheWorkAndTheDueDate()
    {
        // Arrange: a repair for Anna, due in a week
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);
        AddProduct(window);
        var due = DateTime.Today.AddDays(7);
        window.Find("#workDescription").Change(Examples.WorkDescription);
        window.Find("#dueDate").Change(due.ToString("yyyy-MM-dd"));
        Next(window);
        Next(window);

        // Act
        SkipInspectionFee(window);

        // Assert: what the customer signs for, above the lines
        var summary = window.Find(".order-summary").TextContent;
        Assert.Contains(Examples.CustomerName, summary);
        Assert.Contains("Repair", summary);
        Assert.Contains(Examples.WorkDescription, summary);
        Assert.Contains(due.ToString("dd.MM.yyyy"), summary);
    }

    // Step 1: the type, then Next.
    private static void ChooseType(IRenderedComponent<NewOrderWindow> window, string type)
    {
        window.Find("#type").Change(type);
        Next(window);
    }

    // Step 2: finds Anna Hansen, chooses her, then Next. Returns her.
    private CustomerDto ChooseCustomer(IRenderedComponent<NewOrderWindow> window)
    {
        var customer = TestDtos.NewCustomer();
        _customers.Items.Add(customer);
        window.Find("#customer-search").Change(Examples.CustomerName);
        window.Find("button.find-customer").Click();
        window.Find("ul.customer-results button.choose").Click();
        Next(window);
        return customer;
    }

    // Step 3: the first product in the list, then Next.
    private static void AddProduct(IRenderedComponent<NewOrderWindow> window)
    {
        window.Find("button.add-product").Click();
        Next(window);
    }

    // Step 4: the work description, then Next.
    private static void Describe(IRenderedComponent<NewOrderWindow> window)
    {
        window.Find("#workDescription").Change(Examples.WorkDescription);
        Next(window);
    }

    // Step 6: no inspection fee, then Next to the summary.
    private static void SkipInspectionFee(IRenderedComponent<NewOrderWindow> window) => Next(window);

    // Step 3: a manual line, "Extra lining" for 200 (§4).
    private static void AddManualLine(IRenderedComponent<NewOrderWindow> window)
    {
        window.Find("#line-description").Change(Examples.ManualLineDescription);
        window.Find("#line-price").Change(Examples.ManualLinePrice.ToString());
        window.Find("button.add-line").Click();
    }

    private static void Next(IRenderedComponent<NewOrderWindow> window) => window.Find("button.next").Click();

    [Fact]
    public void NewOrderWindow_SignAndCreate_CreatesTheOrderSendsTheSignatureAndOpensIt()
    {
        // Arrange: a repair with Shorten trousers and an inspection fee, and Anna's signature on the tablet
        JSInterop.Setup<string>("signaturePad.toPngBase64", "signature-pad").SetResult(Examples.SignaturePng);
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        var customer = ChooseCustomer(window);
        AddProduct(window);
        Describe(window);
        Next(window);
        window.Find("#inspectionFee").Change(Examples.InspectionFeeAmount.ToString());
        Next(window);
        Next(window);

        // Act: the signature step, with Anna's name filled in
        Assert.Equal(Examples.CustomerName, window.Find("#signerName").GetAttribute("value"));
        window.Find("button.sign").Click();

        // Assert: the order, then the signature with the fee, then the order page
        var navigation = Services.GetRequiredService<NavigationManager>();
        window.WaitForAssertion(() =>
        {
            var order = Assert.Single(_orders.Items);
            Assert.Equal(customer.Id, order.CustomerId);
            Assert.Equal("Repair", order.Type);
            Assert.Contains((order.Id, Examples.CustomerName, Examples.SignaturePng, (decimal?)Examples.InspectionFeeAmount), _orders.Signatures);
            Assert.EndsWith($"/orders/{order.Id}", navigation.Uri);
        });
    }

    [Fact]
    public void NewOrderWindow_SignWithoutASignature_ShowsTheMessageAndCreatesNothing()
    {
        // Arrange: the signature step, with nothing drawn (the pad answers null)
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);
        AddProduct(window);
        Describe(window);
        Next(window);
        SkipInspectionFee(window);
        Next(window);

        // Act
        window.Find("button.sign").Click();

        // Assert
        window.WaitForAssertion(() => Assert.Contains("The customer must sign.", window.Find(".error").TextContent));
        Assert.Empty(_orders.Items);
    }

    [Fact]
    public void NewOrderWindow_SecondStep_ShowsTheStepsDownTheLeftWithDoneAndCurrent()
    {
        // Arrange
        var window = Render<NewOrderWindow>();

        // Act
        ChooseType(window, "Repair");

        // Assert: like the mockup (new-order-window.png): the steps to the left, the first done (✓), the second current (→),
        // and the step's fields to the right
        var steps = window.FindAll(".window-body .steps li");
        Assert.Contains("done", steps[0].ClassList);
        Assert.Contains("current", steps[1].ClassList);
        Assert.DoesNotContain("done", steps[2].ClassList);
        Assert.NotNull(window.Find(".window-body .step-content #customer-search"));
    }

    [Fact]
    public void NewOrderWindow_TestSignatureOn_DrawsATestSignatureOnThePad()
    {
        // Arrange: the test signature is on (the live demo, or "TestSignature": true in appsettings.json), and the signature step
        Services.AddSingleton(new TestSignature(true));
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);
        AddProduct(window);
        Describe(window);
        Next(window);
        SkipInspectionFee(window);
        Next(window);

        // Act
        window.Find("button.test-signature").Click();

        // Assert: the pad gets a made-up signature (wwwroot/signature.js), and Sign and create works as with a drawn one
        JSInterop.VerifyInvoke("signaturePad.drawTestSignature");
    }

    [Fact]
    public void NewOrderWindow_TestSignatureOff_HasNoTestSignatureButton()
    {
        // Arrange: the test signature is off (PageTestContext), like in a real shop, and the signature step
        _products.Items.Add(TestDtos.ShortenTrousers());
        var window = Render<NewOrderWindow>();
        ChooseType(window, "Repair");
        ChooseCustomer(window);
        AddProduct(window);
        Describe(window);
        Next(window);
        SkipInspectionFee(window);

        // Act
        Next(window);

        // Assert: the customer must draw
        Assert.NotNull(window.Find("#signature-pad"));
        Assert.Empty(window.FindAll("button.test-signature"));
    }
}
