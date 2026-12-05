using TailorManager.Core;

namespace TailorManager.Tests;

// The texts the customer reads (MessageTexts): the order confirmation they sign, and the invoice (milestone 3).
public class MessageTextsTests
{
    // The services with fake repositories (TestData/FakeServices.cs). The first order is number 1001.
    private readonly FakeServices _app = new();

    [Fact]
    public void OrderConfirmation_Always_HasTheLinesThePriceTheDueDateAndThePrivacyNotice()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var order = _app.AddOrder(customer.Id);
        order.DueDate = new DateOnly(2026, 12, 11);

        // Act
        var text = MessageTexts.OrderConfirmation(customer, order, null);

        // Assert
        Assert.Contains("ordre 1001", text);
        Assert.Contains(Examples.CustomerName, text);
        Assert.Contains($"1 × {Examples.WorkDescription}: 450 kr", text);
        Assert.Contains("Avtalt pris: 450 kr", text);
        Assert.Contains("Ferdig: 11.12.2026", text);
        Assert.Contains(MessageTexts.PrivacyNotice, text);
        Assert.DoesNotContain("Undersøkelsesgebyr", text);
    }

    [Fact]
    public void OrderConfirmation_WithInspectionFee_HasTheFee()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var order = _app.AddOrder(customer.Id);

        // Act
        var text = MessageTexts.OrderConfirmation(customer, order, Examples.InspectionFeeAmount);

        // Assert
        Assert.Contains("Undersøkelsesgebyr: 150 kr", text);
    }

    [Fact]
    public void Invoice_Always_HasTheNumberTheAmountTheDueDateAndTheAccount()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var order = _app.AddOrder(customer.Id);
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = "1001-1",
            Description = Examples.InvoiceDescription,
            Amount = Examples.InvoiceAmount,
            DueDate = new DateOnly(2026, 12, 18)
        };

        // Act
        var text = MessageTexts.Invoice(customer, order, invoice, Examples.InvoiceAccountNumber);

        // Assert
        Assert.Contains(Examples.CustomerName, text);
        Assert.Contains("faktura 1001-1 for ordre 1001", text);
        Assert.Contains($"{Examples.InvoiceDescription}: 300 kr", text);
        Assert.Contains("innen 18.12.2026", text);
        Assert.Contains(Examples.InvoiceAccountNumber, text);
    }
}
