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
//   OrderService.Measurements.cs    the customer's measurements (milestone 3)
//   OrderService.Signatures.cs      the signed order confirmation (milestone 3)
//   OrderService.Invoices.cs        partial invoices by email, and their payments (milestone 3)
//   OrderService.Privacy.cs         the export and the anonymization of a customer (milestone 3)
public partial class OrderService
{
    private readonly IOrderRepository _repository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly TimeProvider _clock;

    // The clock is TimeProvider.System in the API, and a TestClock in the tests (§4, Dependencies).
    // Times are stored in UTC, because PostgreSQL only takes DateTimeOffset with offset 0. A time from the website
    // (like a fitting at 10:00 +01:00) is the same moment in UTC, so the tests that compare times still pass.
    public OrderService(IOrderRepository repository, ICustomerRepository customerRepository, IProductRepository productRepository,
        INotificationRepository notificationRepository, TimeProvider? clock = null)
    {
        _notificationRepository = notificationRepository;
        _repository = repository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _clock = clock ?? TimeProvider.System;
    }

    // A new order with its lines (§4). InitialAgreedPrice is the sum of the line totals.
    // Milestone 1 had decimal agreedPrice instead of the lines: it is now one manual line.
    public Order AddOrder(Guid customerId, OrderType type, string workDescription, IReadOnlyList<NewOrderLine> lines, Guid? relatedOrderId, DateOnly? dueDate, User employee)
    {
        RequireText(workDescription, "The work description is required.");
        if (lines.Count == 0)
        {
            throw new ArgumentException("Add at least one line.");
        }
        foreach (var line in lines)
        {
            RequireValidLine(line);
        }
        if (type == OrderType.Reclamation)
        {
            RequireValidReclamation(lines, relatedOrderId);
        }
        // The due date can be today, but not before (§2).
        if (dueDate < Today())
        {
            throw new ArgumentException("The due date has passed.");
        }
        if (_customerRepository.GetById(customerId) is null)
        {
            throw new CustomerNotFoundException(customerId);
        }
        RequireSameCustomer(relatedOrderId, customerId);

        var orderLines = lines.Select(line => ToOrderLine(line, type)).ToList();
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Type = type,
            WorkDescription = workDescription,
            Lines = orderLines,
            InitialAgreedPrice = orderLines.Sum(l => l.LineTotal),
            CreatedAt = _clock.GetUtcNow(),
            RelatedOrderId = relatedOrderId,
            DueDate = dueDate
        };
        AddHistory(order, employee, ActivityType.OrderCreated);
        _repository.Add(order);
        return order;
    }

    // A line needs a quantity, and a manual line a description and a price.
    // Zero is allowed: an order can be free of charge (§4, Calculated values).
    private static void RequireValidLine(NewOrderLine line)
    {
        if (line.Quantity < 1)
        {
            throw new ArgumentException("The quantity must be at least 1.");
        }
        if (line.ProductId is null && (string.IsNullOrWhiteSpace(line.Description) || line.UnitPrice is null))
        {
            throw new ArgumentException("A manual line needs a description and a price.");
        }
        if (line.UnitPrice is { } price)
        {
            RequireNotNegative(price, "The price cannot be negative.");
        }
    }

    // A reclamation is linked to the earlier order, and is always covered (§6).
    private static void RequireValidReclamation(IReadOnlyList<NewOrderLine> lines, Guid? relatedOrderId)
    {
        if (relatedOrderId is null)
        {
            throw new ArgumentException("A reclamation needs the earlier order.");
        }
        if (lines.Any(l => l.ProductId is null && l.UnitPrice > 0))
        {
            throw new ArgumentException("A reclamation is covered: a manual line cannot have a price.");
        }
    }

    // A linked order (like a reclamation) must exist, and belong to the same customer (§6).
    private void RequireSameCustomer(Guid? relatedOrderId, Guid customerId)
    {
        if (relatedOrderId is null)
        {
            return;
        }
        var related = _repository.GetById(relatedOrderId.Value) ?? throw new OrderNotFoundException(relatedOrderId.Value);
        if (related.CustomerId != customerId)
        {
            throw new InvalidOperationException("The earlier order belongs to another customer.");
        }
    }

    // A product line copies the product's name and price, and a manual line keeps its own (§4).
    // A reclamation is always covered: every line gets price 0 (§6).
    private OrderLine ToOrderLine(NewOrderLine line, OrderType type)
    {
        var covered = type == OrderType.Reclamation;
        if (line.ProductId is null)
        {
            return new OrderLine { Id = Guid.NewGuid(), Description = line.Description!, Quantity = line.Quantity, UnitPrice = covered ? 0 : line.UnitPrice!.Value };
        }
        var product = _productRepository.GetById(line.ProductId.Value) ?? throw new ProductNotFoundException(line.ProductId.Value);
        if (!product.OrderTypes.Contains(type))
        {
            throw new ArgumentException($"{product.Name} is not for {type} orders.");
        }
        return new OrderLine { Id = Guid.NewGuid(), ProductId = product.Id, Description = product.Name, Quantity = line.Quantity, UnitPrice = covered ? 0 : product.Price };
    }

    // The filters and the sorting run in the repository, so with EF they run in the database (§5, List orders).
    // Without a filter, every order, oldest first.
    public List<Order> ListOrders(OrderFilter? filter = null) => _repository.GetAll(filter ?? new OrderFilter());

    // The queues on the Workshop start page (§5, The queues): per status but Delivered and Cancelled, the payable and the covered orders.
    public IReadOnlyList<StatusCount> GetQueueSummary()
    {
        var orders = _repository.GetAll(new OrderFilter());
        return Enum.GetValues<OrderStatus>()
            .Where(status => status is not (OrderStatus.Delivered or OrderStatus.Cancelled))
            .Select(status => new StatusCount(
                status,
                orders.Count(o => o.Status == status && !o.IsCovered),
                orders.Count(o => o.Status == status && o.IsCovered)))
            .ToList();
    }

    // The fittings in the period, earliest first, with the order number and the customer's name (§5, Today's fittings).
    public IReadOnlyList<FittingOverview> ListFittings(DateTimeOffset from, DateTimeOffset to) =>
        _repository.GetWithFittingsBetween(from, to)
            .SelectMany(order => order.Fittings
                .Where(f => f.ScheduledAt >= from && f.ScheduledAt < to)
                .Select(f => new FittingOverview(order.Id, order.OrderNumber, _customerRepository.GetById(order.CustomerId)?.Name ?? "", f.Id, f.ScheduledAt, f.CompletedAt)))
            .OrderBy(f => f.ScheduledAt)
            .ToList();

    public Order GetOrder(Guid id) =>
        _repository.GetById(id) ?? throw new OrderNotFoundException(id);

    // The order number the shop and the customer use (§5, The order number).
    public Order GetOrderByNumber(int orderNumber) =>
        _repository.GetByNumber(orderNumber) ?? throw new OrderNotFoundException(orderNumber);

    public Order StartOrder(Guid id, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not Submitted.", OrderStatus.Submitted);
        MoveTo(order, OrderStatus.InProgress, employee);
        // An order nobody has goes to the one who starts it (§2). The StatusChanged line already shows who it is.
        if (order.AssignedEmployeeId is null)
        {
            Assign(order, employee);
        }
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

    // Workshop takes the order (§5, Take an order).
    public Order AssignToMe(Guid id, User employee)
    {
        var order = GetOrder(id);
        RequireNotClosed(order);
        if (order.AssignedEmployeeId == employee.Id)
        {
            return order;
        }
        // The employee who had the order is told it was taken over (§2).
        if (order.AssignedEmployeeId is { } previous)
        {
            Notify(previous, order, NotificationType.OrderTakenOver);
        }
        Assign(order, employee);
        AddHistory(order, employee, ActivityType.OrderAssigned);
        return Save(order);
    }

    // The customer cancels (milestone 3). The reason is the note on the status change. Money already paid is
    // refunded outside the system, and a cancellation fee is Later (§2).
    public Order CancelOrder(Guid id, string reason, User employee)
    {
        var order = GetOrder(id);
        RequireNotClosed(order);
        RequireText(reason, "Write why the order is cancelled.");
        RequireNoRunningTimer(order);
        MoveTo(order, OrderStatus.Cancelled, employee);
        order.History[^1].Note = reason;
        return Save(order);
    }

    // A new due date, or none (milestone 3). Both parts can change it, and the history shows the new one.
    public Order ChangeDueDate(Guid id, DateOnly? dueDate, User employee)
    {
        var order = GetOrder(id);
        RequireNotClosed(order);
        if (dueDate < Today())
        {
            throw new ArgumentException("The due date has passed.");
        }
        order.DueDate = dueDate;
        var note = dueDate?.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture) ?? "No due date";
        AddHistory(order, employee, ActivityType.DueDateChanged, note);
        return Save(order);
    }

    // The status set by hand (milestone 3), when the flow does not fit, like an order that waits for fabric.
    // Every change is in the history, with who did it.
    public Order ChangeStatus(Guid id, OrderStatus status, User employee)
    {
        var order = GetOrder(id);
        RequireNotClosed(order);
        if (status is OrderStatus.Delivered or OrderStatus.Cancelled)
        {
            throw new ArgumentException("An order is delivered when it is paid, and cancelled with a reason.");
        }
        if (status == order.Status)
        {
            throw new ArgumentException("The order already has that status.");
        }
        if (status == OrderStatus.ReadyForPickup)
        {
            RequireNoRunningTimer(order);
        }
        MoveTo(order, status, employee);
        if (status == OrderStatus.ReadyForPickup)
        {
            TellReadyForPickup(order, employee);
        }
        return Save(order);
    }

    // The customer is told the order is ready: a notification request in the history, and an SMS and an email
    // with what is left to pay (§4). MessageService sends them.
    public Order MarkReadyForPickup(Guid id, User employee)
    {
        var order = GetOrder(id);
        RequireStatus(order, "The order is not in progress.", OrderStatus.InProgress);
        RequireNoRunningTimer(order);
        MoveTo(order, OrderStatus.ReadyForPickup, employee);
        TellReadyForPickup(order, employee);
        return Save(order);
    }

    // The time the order became ready (for the pickup lists), and the message to the customer.
    private void TellReadyForPickup(Order order, User employee)
    {
        order.ReadyForPickupAt = _clock.GetUtcNow();
        AddHistory(order, employee, ActivityType.NotificationRequested);
        QueueToCustomer(order, customer => MessageTexts.ReadyForPickup(customer, order), employee);
    }

    // The status rules in §4: the action is only allowed in the given statuses.
    private static void RequireStatus(Order order, string message, params OrderStatus[] allowed)
    {
        if (!allowed.Contains(order.Status))
        {
            throw new InvalidOrderStatusException(message);
        }
    }

    // A running timer must be stopped before the work is finished, so the time is charged (OrderService.Timers.cs).
    private static void RequireNoRunningTimer(Order order)
    {
        if (order.Timers.Any(t => t.IsRunning))
        {
            throw new InvalidOperationException("Stop the timer first.");
        }
    }

    // Today is the date in UTC, like the clock. A due date can be today, but not before.
    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);

    // Every status but Delivered and Cancelled: a delivered or cancelled order is closed.
    private static void RequireNotClosed(Order order)
    {
        if (order.Status == OrderStatus.Delivered)
        {
            throw new InvalidOrderStatusException("The order is delivered.");
        }
        if (order.Status == OrderStatus.Cancelled)
        {
            throw new InvalidOrderStatusException("The order is cancelled.");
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

    // The employee who has the order, with the name shown like in the history.
    private static void Assign(Order order, User employee)
    {
        order.AssignedEmployeeId = employee.Id;
        order.AssignedEmployeeName = employee.DisplayName;
    }

    // A notification to one employee about the order (§4).
    private void Notify(Guid employeeId, Order order, NotificationType type) =>
        _notificationRepository.Add(new Notification
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            Type = type,
            CreatedAt = _clock.GetUtcNow()
        });

    // A new status, with a StatusChanged line in the history that stores the status before and after.
    private void MoveTo(Order order, OrderStatus status, User employee)
    {
        var entry = AddHistory(order, employee, ActivityType.StatusChanged);
        entry.FromStatus = order.Status;
        entry.ToStatus = status;
        order.Status = status;
    }

    // A new line in the history, by the employee who did it, at the time on the clock. The history is append-only.
    private OrderHistoryEntry AddHistory(Order order, User employee, ActivityType type, string? note = null, Guid? relatedEntityId = null)
    {
        var entry = OrderHistoryEntry.By(employee);
        entry.Type = type;
        entry.Note = note;
        entry.RelatedEntityId = relatedEntityId;
        entry.OccurredAt = _clock.GetUtcNow();
        order.History.Add(entry);
        return entry;
    }

    private Order Save(Order order)
    {
        _repository.Update(order);
        return order;
    }
}
