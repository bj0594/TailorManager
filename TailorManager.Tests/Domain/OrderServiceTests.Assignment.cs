using TailorManager.Core;

namespace TailorManager.Tests;

// Taking orders and the notifications (§5, milestone 2). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void AssignToMe_Unassigned_AssignsTheEmployeeWithAHistoryEntry()
    {
        // Arrange
        var order = _app.AddOrder();
        var workshop = TestData.NewEmployee(Roles.Workshop);

        // Act
        var result = _service.AssignToMe(order.Id, workshop);

        // Assert
        Assert.Equal(workshop.Id, result.AssignedEmployeeId);
        Assert.Equal(Examples.EmployeeDisplayName, result.AssignedEmployeeName);
        Assert.Single(result.History, h => h.Type == ActivityType.OrderAssigned);
    }

    [Fact]
    public void StartOrder_Unassigned_AssignsTheEmployeeWhoStartsIt()
    {
        // Arrange
        var order = _app.AddOrder();
        var workshop = TestData.NewEmployee(Roles.Workshop);

        // Act
        var result = _service.StartOrder(order.Id, workshop);

        // Assert
        Assert.Equal(workshop.Id, result.AssignedEmployeeId);
    }

    [Fact]
    public void ListOrders_AssignedEmployee_ReturnsOnlyTheirOrders()
    {
        // Arrange: one order taken by the employee, and one nobody has
        var mine = _app.AddOrder();
        _app.AddOrder(workDescription: Examples.OtherWorkDescription);
        var workshop = TestData.NewEmployee(Roles.Workshop);
        _service.AssignToMe(mine.Id, workshop);

        // Act
        var orders = _service.ListOrders(new OrderFilter(AssignedEmployeeId: workshop.Id));

        // Assert
        Assert.Equal(mine.Id, Assert.Single(orders).Id);
    }
}
