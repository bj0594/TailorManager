using System.Globalization;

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

    // Stops the timer, and asks the customer about the amount: a request with the product and the price for the whole
    // quarters. The order waits for the customer, and an approval adds the line (ApproveChange).
    public Order StopTimer(Guid id, Guid timerId, User employee)
    {
        var order = GetOrder(id);
        RequireNotClosed(order);
        var timer = order.Timers.SingleOrDefault(t => t.Id == timerId)
            ?? throw new KeyNotFoundException($"Timer {timerId} was not found.");
        if (!timer.IsRunning)
        {
            throw new InvalidOperationException("The timer is already stopped.");
        }
        timer.StoppedAt = _clock.GetUtcNow();
        if (timer.Quarters == 0)
        {
            AddHistory(order, employee, ActivityType.TimerStopped, "Under 15 minutes: nothing to charge.", timer.Id);
            return Save(order);
        }

        var hours = HoursText(timer);
        AddHistory(order, employee, ActivityType.TimerStopped, $"{hours} h, {timer.Amount.ToString("0.##", CultureInfo.InvariantCulture)} kr", timer.Id);
        var request = new CustomerDecisionRequest
        {
            Id = Guid.NewGuid(),
            ProposedWorkChange = $"{timer.ProductName}: {hours} h",
            ProposedPriceAdjustment = timer.Amount,
            ProductId = timer.ProductId
        };
        timer.DecisionRequestId = request.Id;
        AskCustomer(order, request, employee);
        return Save(order);
    }

    // The hours like "0.75", the same in every language.
    private static string HoursText(WorkTimer timer) => timer.Hours.ToString("0.##", CultureInfo.InvariantCulture);
}
