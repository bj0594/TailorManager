using System.Globalization;
using Bunit;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// InvoiceForm and InvoiceList on the order page (milestone 3). RenderOrder is in OrderDetailsPageTests.cs.
public partial class OrderDetailsPageTests
{
    [Fact]
    public void OrderDetailsPage_FrontDeskSendsAnInvoice_SendsItAndListsIt()
    {
        // Arrange: a deposit for the fabric while the work goes on
        _tokens.Role = Roles.FrontDesk;
        var order = TestDtos.NewOrder() with { Status = "InProgress", OrderNumber = Examples.FirstOrderNumber };
        var page = RenderOrder(order);

        // Act
        page.Find("form.invoice input.description").Change(Examples.InvoiceDescription);
        page.Find("form.invoice input.amount").Change(Examples.InvoiceAmount.ToString(CultureInfo.InvariantCulture));
        page.Find("form.invoice").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains(_orders.SentInvoices, i => i.Id == order.Id && i.Description == Examples.InvoiceDescription && i.Amount == Examples.InvoiceAmount);
            Assert.Contains("1001-1", page.Find("ul.invoices").TextContent);
        });
    }

    [Fact]
    public void OrderDetailsPage_SentInvoice_RegisterPaymentSendsIt()
    {
        // Arrange: the deposit is paid while the work goes on
        _tokens.Role = Roles.FrontDesk;
        var invoice = new InvoiceDto(Guid.NewGuid(), "1001-1", Examples.InvoiceDescription, Examples.InvoiceAmount, new DateOnly(2026, 12, 18), "Sent", null);
        var order = TestDtos.NewOrder() with { Status = "InProgress", Invoices = [invoice] };
        var page = RenderOrder(order);

        // Act
        page.Find("form.invoice-payment input.reference").Change(Examples.InvoiceTransactionReference);
        page.Find("form.invoice-payment").Submit();

        // Assert
        page.WaitForAssertion(() =>
        {
            Assert.Contains((order.Id, invoice.Id, Examples.InvoiceTransactionReference), _orders.InvoicePayments);
            Assert.Contains("Paid", page.Find("ul.invoices").TextContent);
        });
    }
}
