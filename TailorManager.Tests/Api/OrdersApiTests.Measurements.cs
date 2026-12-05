using TailorManager.Core;

namespace TailorManager.Tests;

// POST /orders/{orderId}/measurements (api.md, milestone 3). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Theory]
    [InlineData(Roles.FrontDesk)]
    [InlineData(Roles.Workshop)]
    public async Task PostOrdersMeasurements_EitherPart_ReturnsOkWithTheMeasurement(string role)
    {
        // Arrange: Kari makes the order, and Kari or Ola measures the customer
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();
        var client = await _factory.LogInAsAsync(role);

        // Act
        var response = await client.RecordMeasurementAsync(order.Id);

        // Assert
        var body = await response.ReadOrderAsync();
        var measurement = Assert.Single(body.Measurements!);
        Assert.Equal(Examples.MeasurementName, measurement.Name);
        Assert.Equal(Examples.MeasurementValue, measurement.ValueCm);
    }
}
