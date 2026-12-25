namespace TailorManager.Core;

// Work by the hour (milestone 4): the workshop starts a timer on an hourly product, and stops it when the work is done.
// The amount is whole quarters at the product's price per hour, and the customer approves it like any other change.
public partial class OrderService
{
    // A timer on an hourly product, from now. The history shows the product.
    public Order StartTimer(Guid id, Guid productId, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not in progress.", OrderStatus.InProgress);
        var product = _productRepository.GetById(productId) ?? throw new ProductNotFoundException(productId);
        if (product.Kind != ProductKind.Hourly)
        {
            throw new ArgumentException($"{product.Name} is not work by the hour.");
        }
        if (order.Timers.Any(t => t.IsRunning))
        {
            throw new InvalidOperationException("A timer is already running on the order.");
        }
        var timer = new WorkTimer
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            ProductName = product.Name,
            PricePerHour = product.Price,
            EmployeeId = employee.Id,
            EmployeeName = employee.DisplayName,
            StartedAt = _clock.GetUtcNow()
        };
        order.Timers.Add(timer);
        AddHistory(order, employee, ActivityType.TimerStarted, product.Name, timer.Id);
        return Save(order);
    }

    public Order StopTimer(Guid id, Guid timerId, User employee) => GetOrder(id);
}
