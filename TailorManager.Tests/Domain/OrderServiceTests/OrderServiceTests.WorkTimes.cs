using TailorManager.Core;

namespace TailorManager.Tests;

// How fast the work goes, for the admin's tracking page (milestone 4). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    // An order the employee starts, and marks ready the given number of minutes later.
    private void FinishAfter(int minutes, User employee)
    {
        var order = _app.AddOrder();
        _service.StartOrder(order.Id, employee);
        _app.Clock.Advance(TimeSpan.FromMinutes(minutes));
        _service.MarkReadyForPickup(order.Id, employee);
    }

    [Fact]
    public void GetWorkTimes_StartedAndReady_GivesTheMinutes()
    {
        // Arrange: an hour and a half from "Start the work" to "Ready for pickup"
        FinishAfter(90, _app.Employee);

        // Act
        var report = _service.GetWorkTimes();

        // Assert
        var order = Assert.Single(report.Orders);
        Assert.Equal(90, order.Minutes);
        Assert.Equal(Examples.EmployeeDisplayName, order.EmployeeName);
    }

    [Fact]
    public void GetWorkTimes_OrderNotReady_IsLeftOut()
    {
        // Arrange: the work has started, but is not finished
        _app.AddOrderInProgress();

        // Act
        var report = _service.GetWorkTimes();

        // Assert
        Assert.Empty(report.Orders);
    }

    [Fact]
    public void GetWorkTimes_TwoOrdersByOneEmployee_GivesTheirAverage()
    {
        // Arrange: one hour and two hours
        FinishAfter(60, _app.Employee);
        FinishAfter(120, _app.Employee);

        // Act
        var report = _service.GetWorkTimes();

        // Assert
        var employee = Assert.Single(report.Employees);
        Assert.Equal(2, employee.Orders);
        Assert.Equal(90, employee.AverageMinutes);
    }
}
