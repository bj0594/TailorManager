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
}
