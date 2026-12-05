namespace TailorManager.Core;

// The customer's measurements on the order (milestone 3). Both parts record them: at the counter and at a fitting.
public partial class OrderService
{
    public Order RecordMeasurement(Guid id, string name, decimal valueCm, User employee) => throw new NotImplementedException();
}
