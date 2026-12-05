namespace TailorManager.Core;

// Everything the shop stores about a customer (§5, Export and anonymize a customer): the right of access (Personvern.md).
// The signatures' pictures are not in the orders' JSON: GET /orders/{orderId}/signatures/{signatureId} gives each one.
public record CustomerExport(Customer Customer, IReadOnlyList<Order> Orders, DateTimeOffset ExportedAt);
