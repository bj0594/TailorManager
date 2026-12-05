namespace TailorManager.Api;

// POST /orders/{orderId}/invoices (milestone 3): what the invoice is for, the amount, and the due date.
// The account number is the shop's, from the settings (Invoice:AccountNumber).
public record SendInvoiceRequest(string Description, decimal Amount, DateOnly DueDate);
