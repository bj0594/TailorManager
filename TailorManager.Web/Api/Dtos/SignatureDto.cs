namespace TailorManager.Web.Api;

// The customer's signature on the order confirmation, as the API sends it, without the picture (OrderSignature in §4, milestone 3).
// GetSignatureImageAsync reads the picture.
public record SignatureDto(Guid Id, string SignerName, DateTimeOffset SignedAt, string SignedText);
