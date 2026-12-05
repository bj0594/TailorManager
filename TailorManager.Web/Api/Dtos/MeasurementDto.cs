namespace TailorManager.Web.Api;

// One of the customer's measurements on the order, in centimetres, as the API sends it (Measurement in §4, milestone 3).
public record MeasurementDto(Guid Id, string Name, decimal ValueCm, DateTimeOffset TakenAt, string? TakenByName);
