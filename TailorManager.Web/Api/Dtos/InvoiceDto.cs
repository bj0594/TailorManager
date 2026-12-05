namespace TailorManager.Web.Api;

// An invoice for part of the price, as the API sends it (Invoice in §4, milestone 3). Status is "Sent" or "Paid".
public record InvoiceDto(Guid Id, string InvoiceNumber, string Description, decimal Amount, DateOnly DueDate, string Status, DateTimeOffset? PaidAt);
