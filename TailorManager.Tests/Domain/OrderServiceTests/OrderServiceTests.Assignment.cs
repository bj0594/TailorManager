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

    [Fact]
    public void AssignToMe_AnotherEmployeesOrder_MovesItAndNotifiesThem()
    {
        // Arrange: Ola has the order
        var order = _app.AddOrder();
        var ola = TestData.NewEmployee(Roles.Workshop);
        var kari = TestData.NewEmployee(Roles.Workshop);
        _service.AssignToMe(order.Id, ola);

        // Act: Kari takes it
        var result = _service.AssignToMe(order.Id, kari);

        // Assert
        Assert.Equal(kari.Id, result.AssignedEmployeeId);
        var notification = Assert.Single(_app.NotificationRepository.GetForEmployee(ola.Id));
        Assert.Equal(NotificationType.OrderTakenOver, notification.Type);
        Assert.Equal(order.OrderNumber, notification.OrderNumber);
    }

    [Fact]
    public void AssignToMe_AlreadyMine_ChangesNothing()
    {
        // Arrange
        var order = _app.AddOrder();
        var workshop = TestData.NewEmployee(Roles.Workshop);
        _service.AssignToMe(order.Id, workshop);

        // Act
        var result = _service.AssignToMe(order.Id, workshop);

        // Assert: one history entry, and no notification to themselves
        Assert.Single(result.History, h => h.Type == ActivityType.OrderAssigned);
        Assert.Empty(_app.NotificationRepository.GetForEmployee(workshop.Id));
    }
}
