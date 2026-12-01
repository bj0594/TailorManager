using TailorManager.Core.Repository;

namespace TailorManager.Core;

// The rules for orders (§4). One method per action in §2, and each method:
// finds the order, checks the status and the input, changes the order, writes the history, and saves.
// The class is split by feature into partial files:
//   OrderService.cs                 create, list, get, start, work notes, ready for pickup, and the shared helpers
//   OrderService.Decisions.cs       customer decisions and approved changes
//   OrderService.Fittings.cs        fittings
//   OrderService.Communications.cs  emails and SMS
//   OrderService.Approvals.cs       the initial approval and the inspection fee agreement
//   OrderService.Payments.cs        payment and delivery
public partial class OrderService
{
    private readonly IOrderRepository _repository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly TimeProvider _clock;

    // The clock is TimeProvider.System in the API, and a TestClock in the tests (§4, Dependencies).
    // Times are stored in UTC, because PostgreSQL only takes DateTimeOffset with offset 0. A time from the website
    // (like a fitting at 10:00 +01:00) is the same moment in UTC, so the tests that compare times still pass.
    public OrderService(IOrderRepository repository, ICustomerRepository customerRepository, IProductRepository productRepository, TimeProvider? clock = null)
    {
        _repository = repository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _clock = clock ?? TimeProvider.System;
    }

    public Order AddOrder(Guid customerId, OrderType type, string workDescription, decimal agreedPrice, Guid? relatedOrderId, User employee)
    {
        RequireText(workDescription, "The work description is required.");

        // Zero is allowed: an order can be free of charge (§4, Calculated values).
        RequireNotNegative(agreedPrice, "The price cannot be negative.");
        if (_customerRepository.GetById(customerId) is null)
        {
            throw new CustomerNotFoundException(customerId);
        }

        // A linked order (like a reclamation) must belong to the same customer (§6).
        if (relatedOrderId is not null)
        {
            var related = _repository.GetById(relatedOrderId.Value) ?? throw new OrderNotFoundException(relatedOrderId.Value);
            if (related.CustomerId != customerId)
            {
                throw new InvalidOperationException("The earlier order belongs to another customer.");
            }
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Type = type,
            WorkDescription = workDescription,
            InitialAgreedPrice = agreedPrice,
            CreatedAt = _clock.GetUtcNow(),
            RelatedOrderId = relatedOrderId
        };
        AddHistory(order, employee, ActivityType.OrderCreated);
        _repository.Add(order);
        return order;
    }

    // An order with lines (§4, milestone 2). InitialAgreedPrice is the sum of the line totals.
    public Order AddOrder(Guid customerId, OrderType type, string workDescription, IReadOnlyList<NewOrderLine> lines, Guid? relatedOrderId, DateOnly? dueDate, User employee)
    {
        RequireText(workDescription, "The work description is required.");
        foreach (var line in lines.Where(l => l.UnitPrice is not null))
        {
            RequireNotNegative(line.UnitPrice!.Value, "The price cannot be negative.");
        }
        if (_customerRepository.GetById(customerId) is null)
        {
            throw new CustomerNotFoundException(customerId);
        }
        if (relatedOrderId is not null)
        {
            var related = _repository.GetById(relatedOrderId.Value) ?? throw new OrderNotFoundException(relatedOrderId.Value);
            if (related.CustomerId != customerId)
            {
                throw new InvalidOperationException("The earlier order belongs to another customer.");
            }
        }
        var orderLines = lines.Select(ToOrderLine).ToList();
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Type = type,
            WorkDescription = workDescription,
            Lines = orderLines,
            InitialAgreedPrice = orderLines.Sum(l => l.LineTotal),
            CreatedAt = _clock.GetUtcNow(),
            RelatedOrderId = relatedOrderId
        };
        AddHistory(order, employee, ActivityType.OrderCreated);
        _repository.Add(order);
        return order;
    }

    // A product line copies the product's name and price, and a manual line keeps its own (§4).
    private OrderLine ToOrderLine(NewOrderLine line)
    {
        if (line.ProductId is null)
        {
            return new OrderLine { Id = Guid.NewGuid(), Description = line.Description!, Quantity = line.Quantity, UnitPrice = line.UnitPrice!.Value };
        }
        var product = _productRepository.GetById(line.ProductId.Value)!;
        return new OrderLine { Id = Guid.NewGuid(), ProductId = product.Id, Description = product.Name, Quantity = line.Quantity, UnitPrice = product.Price };
    }

    // The filters run in the repository, so with EF they run in the database (§5, List orders).
    public List<Order> ListOrders(OrderStatus? status = null, Guid? customerId = null) =>
        _repository.GetAll(status, customerId);

    public Order GetOrder(Guid id) =>
        _repository.GetById(id) ?? throw new OrderNotFoundException(id);

    public Order StartOrder(Guid id, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not Submitted.", OrderStatus.Submitted);
        MoveTo(order, OrderStatus.InProgress, employee);
        return Save(order);
    }

    public Order AddWorkNote(Guid id, string note, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not in progress.", OrderStatus.InProgress);
        RequireText(note, "The note is required.");
        AddHistory(order, employee, ActivityType.WorkNoteAdded, note);
        return Save(order);
    }

    // The customer is told the order is ready: a notification request in the history (§4). Nothing is sent from Core.
    public Order MarkReadyForPickup(Guid id, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not in progress.", OrderStatus.InProgress);
        MoveTo(order, OrderStatus.ReadyForPickup, employee);
        AddHistory(order, employee, ActivityType.NotificationRequested);
        return Save(order);
    }

    // The status rules in §4: the action is only allowed in the given statuses.
    private static void RequireStatus(Order order, string message, params OrderStatus[] allowed)
    {
        if (!allowed.Contains(order.Status))
        {
            throw new InvalidOrderStatusException(message);
        }
    }

    // A text field that must have something in it. The message is what the API answers with 400.
    private static void RequireText(string? value, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(message);
        }
    }

    // An amount that may be zero, but not below. The message is what the API answers with 400.
    private static void RequireNotNegative(decimal amount, string message)
    {
        if (amount < 0)
        {
            throw new ArgumentException(message);
        }
    }

    // A new status, with a StatusChanged line in the history.
    private void MoveTo(Order order, OrderStatus status, User employee)
    {
        order.Status = status;
        AddHistory(order, employee, ActivityType.StatusChanged);
    }

    // A new line in the history, by the employee who did it, at the time on the clock. The history is append-only.
    private void AddHistory(Order order, User employee, ActivityType type, string? note = null, Guid? relatedEntityId = null)
    {
        var entry = OrderHistoryEntry.By(employee);
        entry.Type = type;
        entry.Note = note;
        entry.RelatedEntityId = relatedEntityId;
        entry.OccurredAt = _clock.GetUtcNow();
        order.History.Add(entry);
    }

    private Order Save(Order order)
    {
        _repository.Update(order);
        return order;
    }
}
