namespace TailorManager.Core;

// The customer's measurements on the order (milestone 3). Both parts record them: at the counter and at a fitting.
public partial class OrderService
{
    // A name the order has already (without case and spaces) gets the new value: the latest measurement counts (§6).
    public Order RecordMeasurement(Guid id, string name, decimal valueCm, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is delivered.", OrderStatus.Submitted, OrderStatus.InProgress, OrderStatus.WaitingForCustomer,
            OrderStatus.WaitingForFitting, OrderStatus.ReadyForPickup);
        RequireText(name, "The measurement needs a name.");
        if (valueCm <= 0 || valueCm >= 300)
        {
            throw new ArgumentException("The measurement must be more than 0 and less than 300 cm.");
        }
        var trimmed = name.Trim();
        var measurement = order.Measurements.FirstOrDefault(m => string.Equals(m.Name, trimmed, StringComparison.OrdinalIgnoreCase));
        if (measurement is null)
        {
            measurement = new Measurement { Id = Guid.NewGuid(), Name = trimmed };
            order.Measurements.Add(measurement);
        }
        measurement.ValueCm = valueCm;
        measurement.TakenAt = _clock.GetUtcNow();
        measurement.TakenByName = employee.DisplayName;
        AddHistory(order, employee, ActivityType.MeasurementRecorded, $"{measurement.Name}: {Centimetres(valueCm)} cm", measurement.Id);
        return Save(order);
    }

    // A value like 92 or 92,5, the same on every machine (no culture settings).
    private static string Centimetres(decimal value) =>
        value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
}
