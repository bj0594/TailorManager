namespace TailorManager.Api;

// POST /orders/{orderId}/measurements (milestone 3): a name, like "Brystvidde", and the value in centimetres.
public record RecordMeasurementRequest(string Name, decimal ValueCm);
