namespace TailorManager.Core;

// The customer's measurements on the order (milestone 3). Both parts record them: at the counter and at a fitting.
public partial class OrderService
{
    public Order RecordMeasurement(Guid id, string name, decimal valueCm, User employee)
    {
        var order = GetOrder(id);
        var measurement = new Measurement
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            ValueCm = valueCm,
            TakenAt = _clock.GetUtcNow(),
            TakenByName = employee.DisplayName
        };
        order.Measurements.Add(measurement);
        AddHistory(order, employee, ActivityType.MeasurementRecorded, $"{measurement.Name}: {Centimetres(valueCm)} cm", measurement.Id);
        return Save(order);
    }

    // A value like 92 or 92,5, the same on every machine (no culture settings).
    private static string Centimetres(decimal value) =>
        value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
}
