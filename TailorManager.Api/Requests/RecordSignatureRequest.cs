namespace TailorManager.Api;

// POST /orders/{orderId}/signatures (milestone 3): who signed, the signature as a PNG in base64 (from the tablet's canvas),
// and the inspection fee when the customer agrees to one.
public record RecordSignatureRequest(string SignerName, string ImagePngBase64, decimal? InspectionFee);
