using System.Text.Json.Serialization;

namespace TailorManager.Core;

// The customer's signature on the order confirmation, from the tablet at the counter (milestone 3).
// The text the customer saw is stored with it, so the signature can be checked later, even if the order changes.
public class OrderSignature
{
    public Guid Id { get; set; }
    public string SignerName { get; set; } = "";
    public DateTimeOffset SignedAt { get; set; }
    public string SignedText { get; set; } = "";

    // The signature as a PNG. It is left out of the order's JSON, so every order read stays small:
    // GET /orders/{orderId}/signatures/{signatureId} gives the picture.
    [JsonIgnore]
    public byte[] Image { get; set; } = [];
}
