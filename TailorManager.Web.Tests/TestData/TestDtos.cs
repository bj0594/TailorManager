using System.Text.Json;
using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// The DTOs with the example values from §4, as the API would send them.
// Change one value with `with`: TestDtos.NewOrder() with { Status = "InProgress" }.
public static class TestDtos
{
    public static CustomerDto NewCustomer(string name = Examples.CustomerName) =>
        new(Guid.NewGuid(), name, Examples.CustomerPhone, Examples.CustomerEmail, Examples.CustomerAddress);

    // A new order has the agreed price as the current price and as the balance, and the status Submitted.
    public static OrderDto NewOrder(Guid? customerId = null, string workDescription = Examples.WorkDescription) =>
        new(Guid.NewGuid(), customerId ?? Guid.NewGuid(), "NewGarment", workDescription,
            Examples.AgreedPrice, Examples.AgreedPrice, Examples.AgreedPrice, "Submitted", DateTimeOffset.Now, null);

    // A pending request for the change and the price adjustment in §4, for an order that is WaitingForCustomer.
    public static CustomerDecisionRequestDto NewDecisionRequest(decimal? proposedPriceAdjustment = Examples.ProposedPriceAdjustment) =>
        new(Guid.NewGuid(), Examples.ProposedWorkChange, proposedPriceAdjustment, "Pending");

    // A fitting two days from now that is not completed, for an order that is WaitingForFitting.
    public static FittingDto NewFitting() => new(Guid.NewGuid(), DateTimeOffset.Now.AddDays(2), null, null);

    // The request or the fitting on the order, with its line in the history, like the API.
    // The timeline shows them by that line, with Approve and Reject, or Complete (milestone 2).
    public static OrderDto WithRequest(this OrderDto order, CustomerDecisionRequestDto request) => order with
    {
        CustomerDecisionRequests = [.. order.CustomerDecisionRequests ?? [], request],
        History = [.. order.History ?? [], new OrderHistoryDto("CustomerDecisionRequested", DateTimeOffset.Now, "Ola N.", null, request.Id)]
    };

    public static OrderDto WithFitting(this OrderDto order, FittingDto fitting) => order with
    {
        Fittings = [.. order.Fittings ?? [], fitting],
        History = [.. order.History ?? [], new OrderHistoryDto("FittingScheduled", DateTimeOffset.Now, "Ola N.", null, fitting.Id)]
    };

    // The products in §4 the tests use: one for Repair and Reclamation, and one only for NewGarment.
    public static ProductDto ShortenTrousers() => new(Guid.NewGuid(), "Shorten trousers", "Service", 450m, ["Repair", "Reclamation"]);
    public static ProductDto BunadApron() => new(Guid.NewGuid(), "Bunad apron", "Product", 1800m, ["NewGarment"]);

    // An employee as GET /admin/employees sends it, active.
    public static EmployeeDto NewEmployee(string firstName = "Kari", string role = Roles.FrontDesk) =>
        new(Guid.NewGuid(), $"{firstName.ToLowerInvariant()}@tailor.no", firstName, "Nordmann", role, false);

    // Work by the hour (milestone 4): the product for the timer, and a timer that runs or is stopped after 50 minutes.
    public static ProductDto TailoringByTheHour() => new(Guid.NewGuid(), "Tailoring work, per hour", "Hourly", 800m, []);

    public static WorkTimerDto NewTimer(bool running) => running
        ? new(Guid.NewGuid(), Guid.NewGuid(), "Tailoring work, per hour", 800m, "Ola N.", DateTimeOffset.Now.AddMinutes(-20), null, true, 0m, 0m)
        : new(Guid.NewGuid(), Guid.NewGuid(), "Tailoring work, per hour", 800m, "Ola N.", DateTimeOffset.Now.AddMinutes(-50), DateTimeOffset.Now, false, 0.75m, 600m);

    // A notification about an order, not read yet.
    public static NotificationDto NewNotification(Guid orderId, string type = "CustomerReplied") =>
        new(Guid.NewGuid(), orderId, Examples.FirstOrderNumber, type, DateTimeOffset.Now, null);

    // The JSON the API sends for an object, with camelCase names, for _handler.Respond in the client tests.
    public static string ToJson(object value) => JsonSerializer.Serialize(value, JsonSerializerOptions.Web);
}
