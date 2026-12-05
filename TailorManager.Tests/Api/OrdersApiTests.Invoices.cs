using System.Net;

namespace TailorManager.Tests;

// POST /orders/{orderId}/invoices and …/invoices/{invoiceId}/payments (api.md, milestone 3). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersInvoices_FrontDesk_ReturnsOkWithTheInvoiceAndTheEmail()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.SendInvoiceAsync(order.Id);

        // Assert: the invoice, and the email with the shop's account number from the settings
        var body = await response.ReadOrderAsync();
        var invoice = Assert.Single(body.Invoices!);
        Assert.Equal(Examples.InvoiceAmount, invoice.Amount);
        Assert.Equal("Sent", invoice.Status);
        var email = Assert.Single(body.Communications);
        Assert.Contains(Examples.InvoiceAccountNumber, email.Content);
    }

    [Fact]
    public async Task PostOrdersInvoices_Workshop_ReturnsForbidden()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await workshop.SendInvoiceAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersInvoicePayments_SentInvoice_ReturnsOkWithThePayment()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();
        var invoice = (await (await frontDesk.SendInvoiceAsync(order.Id)).ReadOrderAsync()).Invoices!.Single();

        // Act
        var response = await frontDesk.RegisterInvoicePaymentAsync(order.Id, invoice.Id);

        // Assert
        var body = await response.ReadOrderAsync();
        Assert.Equal("Paid", body.Invoices!.Single().Status);
        Assert.Equal(invoice.Id, Assert.Single(body.Payments).InvoiceId);
        Assert.Equal(Examples.AgreedPrice - Examples.InvoiceAmount, body.OutstandingBalance);
    }
}
