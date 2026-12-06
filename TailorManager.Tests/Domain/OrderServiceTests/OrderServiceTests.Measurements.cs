using TailorManager.Core;

namespace TailorManager.Tests;

// The customer's measurements (OrderService.Measurements.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void RecordMeasurement_NewName_AddsItWithAHistoryEntry()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act
        var result = _service.RecordMeasurement(order.Id, Examples.MeasurementName, Examples.MeasurementValue, _app.Employee);

        // Assert
        var measurement = Assert.Single(result.Measurements);
        Assert.Equal(Examples.MeasurementName, measurement.Name);
        Assert.Equal(Examples.MeasurementValue, measurement.ValueCm);
        Assert.Equal(Examples.EmployeeDisplayName, measurement.TakenByName);
        var entry = Assert.Single(result.History, h => h.Type == ActivityType.MeasurementRecorded);
        Assert.Equal("Brystvidde: 92 cm", entry.Note);
        Assert.Equal(measurement.Id, entry.RelatedEntityId);
    }

    [Fact]
    public void RecordMeasurement_SameName_ReplacesTheValue()
    {
        // Arrange
        var order = _app.AddOrder();
        _service.RecordMeasurement(order.Id, Examples.MeasurementName, Examples.MeasurementValue, _app.Employee);

        // Act: measured again at the fitting, with another way of writing the name
        var result = _service.RecordMeasurement(order.Id, "brystvidde ", Examples.NewMeasurementValue, _app.Employee);

        // Assert: one measurement, with the latest value, and both in the history
        var measurement = Assert.Single(result.Measurements);
        Assert.Equal(Examples.NewMeasurementValue, measurement.ValueCm);
        Assert.Equal(2, result.History.Count(h => h.Type == ActivityType.MeasurementRecorded));
    }

    [Theory]
    [InlineData("", 92)]
    [InlineData(Examples.MeasurementName, 0)]
    [InlineData(Examples.MeasurementName, -5)]
    [InlineData(Examples.MeasurementName, 300)]
    public void RecordMeasurement_InvalidInput_ThrowsAndChangesNothing(string name, int valueCm)
    {
        // Arrange
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => _service.RecordMeasurement(order.Id, name, valueCm, _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).Measurements);
    }

    [Fact]
    public void RecordMeasurement_DeliveredOrder_ThrowsInvalidOrderStatusException()
    {
        // Arrange
        var order = _app.AddDeliveredOrder();

        // Act + Assert
        var error = Assert.Throws<InvalidOrderStatusException>(() =>
            _service.RecordMeasurement(order.Id, Examples.MeasurementName, Examples.MeasurementValue, _app.Employee));
        Assert.Equal("The order is delivered.", error.Message);
        Assert.Empty(_service.GetOrder(order.Id).Measurements);
    }
}
