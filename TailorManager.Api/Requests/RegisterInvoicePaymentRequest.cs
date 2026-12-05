namespace TailorManager.Api;

// POST /orders/{orderId}/invoices/{invoiceId}/payments (milestone 3): the amount is the invoice's.
public record RegisterInvoicePaymentRequest(string TransactionReference);
