using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// The same tests for every implementation of IOrderRepository.
public abstract class OrderRepositoryContractTests
{
    protected abstract IOrderRepository CreateRepository();

    // Reads through a new repository, so nothing comes from what EF remembers.
    protected virtual IOrderRepository Reopen(IOrderRepository repository) => repository;

    [Fact]
    public void Add_ThenGetById_ReturnsTheSameObject()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();

        // Act
        repository.Add(order);

        // Assert
        var found = repository.GetById(order.Id);
        Assert.NotNull(found);
        Assert.Equal(Examples.WorkDescription, found.WorkDescription);
    }

    [Fact]
    public void Add_ThenGetById_KeepsTheHistory()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        order.History.Add(OrderHistoryEntry.By(TestData.NewEmployee()));

        // Act
        repository.Add(order);

        // Assert
        var stored = Reopen(repository).GetById(order.Id)!;
        var entry = Assert.Single(stored.History);
        Assert.Equal(Examples.EmployeeDisplayName, entry.ActorDisplayName);
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNull()
    {
        // Arrange
        var repository = CreateRepository();

        // Act
        var found = repository.GetById(Guid.NewGuid());

        // Assert
        Assert.Null(found);
    }

    [Fact]
    public void GetAll_AfterTwoAdded_ContainsBoth()
    {
        // Arrange
        var repository = CreateRepository();
        var first = TestData.NewOrder();
        var second = TestData.NewOrder(workDescription: Examples.OtherWorkDescription);
        repository.Add(first);
        repository.Add(second);

        // Act
        var all = repository.GetAll(new OrderFilter());

        // Assert
        Assert.Contains(all, o => o.Id == first.Id);
        Assert.Contains(all, o => o.Id == second.Id);
    }

    [Fact]
    public void Update_ChangedOrder_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);

        // Act
        order.Status = OrderStatus.InProgress;
        repository.Update(order);

        // Assert
        Assert.Equal(OrderStatus.InProgress, Reopen(repository).GetById(order.Id)!.Status);
    }

    [Fact]
    public void Update_NewPayment_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);

        // Act
        order.Payments.Add(new Payment { Id = Guid.NewGuid(), Amount = Examples.PaymentAmount, TransactionReference = Examples.TransactionReference });
        repository.Update(order);

        // Assert
        var payment = Assert.Single(Reopen(repository).GetById(order.Id)!.Payments);
        Assert.Equal(Examples.PaymentAmount, payment.Amount);
        Assert.Equal(Examples.TransactionReference, payment.TransactionReference);
    }

    [Fact]
    public void Update_NewHistoryEntry_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);

        // Act
        var entry = OrderHistoryEntry.By(TestData.NewEmployee());
        entry.Type = ActivityType.StatusChanged;
        order.History.Add(entry);
        repository.Update(order);

        // Assert
        var stored = Reopen(repository).GetById(order.Id)!;
        Assert.Equal(ActivityType.StatusChanged, Assert.Single(stored.History).Type);
    }

    [Fact]
    public void GetAll_WithStatusAndCustomer_ReturnsOnlyMatching()
    {
        // Arrange
        var repository = CreateRepository();
        var customerId = Guid.NewGuid();
        var match = TestData.NewOrder(customerId);
        match.Status = OrderStatus.InProgress;
        var otherStatus = TestData.NewOrder(customerId, Examples.OtherWorkDescription);
        var otherCustomer = TestData.NewOrder();
        otherCustomer.Status = OrderStatus.InProgress;
        repository.Add(match);
        repository.Add(otherStatus);
        repository.Add(otherCustomer);

        // Act
        var found = Reopen(repository).GetAll(new OrderFilter(OrderStatus.InProgress, customerId));

        // Assert
        Assert.Equal(match.Id, Assert.Single(found).Id);
    }

    [Fact]
    public void GetById_HistoryAddedOutOfOrder_ReturnsItOldestFirst()
    {
        // Arrange: the later entry is added first
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        var createdAt = new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);
        order.History.Add(new OrderHistoryEntry { Id = Guid.NewGuid(), Type = ActivityType.StatusChanged, OccurredAt = createdAt.AddHours(1) });
        order.History.Add(new OrderHistoryEntry { Id = Guid.NewGuid(), Type = ActivityType.OrderCreated, OccurredAt = createdAt });
        repository.Add(order);

        // Act
        var found = Reopen(repository).GetById(order.Id);

        // Assert
        Assert.Equal(new[] { ActivityType.OrderCreated, ActivityType.StatusChanged }, found!.History.Select(h => h.Type));
    }

    [Fact]
    public void Update_NewCustomerDecisionRequest_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);

        // Act
        order.CustomerDecisionRequests.Add(new CustomerDecisionRequest { Id = Guid.NewGuid(), ProposedWorkChange = Examples.ProposedWorkChange, ProposedPriceAdjustment = Examples.ProposedPriceAdjustment });
        repository.Update(order);

        // Assert
        var request = Assert.Single(Reopen(repository).GetById(order.Id)!.CustomerDecisionRequests);
        Assert.Equal(Examples.ProposedWorkChange, request.ProposedWorkChange);
        Assert.Equal(Examples.ProposedPriceAdjustment, request.ProposedPriceAdjustment);
        Assert.Equal(DecisionStatus.Pending, request.Status);
    }

    [Fact]
    public void Update_NewApprovalAndPriceAdjustment_AreStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);
        var approval = new CustomerApproval { Id = Guid.NewGuid(), Scope = ApprovalScope.WorkChange, Method = ApprovalMethod.Email, ApprovedTerms = Examples.ProposedWorkChange };

        // Act
        order.CustomerApprovals.Add(approval);
        order.ApprovedPriceAdjustments.Add(new PriceAdjustment { Id = Guid.NewGuid(), Description = Examples.ProposedWorkChange, Amount = Examples.ProposedPriceAdjustment, CustomerApprovalId = approval.Id });
        repository.Update(order);

        // Assert
        var found = Reopen(repository).GetById(order.Id)!;
        Assert.Equal(ApprovalScope.WorkChange, Assert.Single(found.CustomerApprovals).Scope);
        Assert.Equal(approval.Id, Assert.Single(found.ApprovedPriceAdjustments).CustomerApprovalId);
        Assert.Equal(Examples.AgreedPrice + Examples.ProposedPriceAdjustment, found.CurrentAgreedPrice);
    }

    [Fact]
    public void Update_NewFitting_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);
        var scheduledAt = new DateTimeOffset(2026, 11, 4, 10, 0, 0, TimeSpan.Zero);

        // Act
        order.Fittings.Add(new FittingAppointment { Id = Guid.NewGuid(), ScheduledAt = scheduledAt });
        repository.Update(order);

        // Assert
        var fitting = Assert.Single(Reopen(repository).GetById(order.Id)!.Fittings);
        Assert.Equal(scheduledAt, fitting.ScheduledAt);
        Assert.Null(fitting.Outcome);
    }

    [Fact]
    public void Update_NewCommunication_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);

        // Act
        order.Communications.Add(TestData.NewCommunication());
        repository.Update(order);

        // Assert
        var communication = Assert.Single(Reopen(repository).GetById(order.Id)!.Communications);
        Assert.Equal(Examples.CommunicationContent, communication.Content);
        Assert.Equal(CommunicationDirection.Incoming, communication.Direction);
    }

    [Fact]
    public void Update_NewInitialApproval_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);

        // Act
        order.CustomerApprovals.Add(new CustomerApproval { Id = Guid.NewGuid(), Scope = ApprovalScope.InitialOrder, Method = ApprovalMethod.SignedForm, DocumentReference = Examples.ApprovalDocumentReference, ApprovedAmount = Examples.AgreedPrice });
        repository.Update(order);

        // Assert
        var approval = Assert.Single(Reopen(repository).GetById(order.Id)!.CustomerApprovals);
        Assert.Equal(ApprovalScope.InitialOrder, approval.Scope);
        Assert.Equal(Examples.ApprovalDocumentReference, approval.DocumentReference);
    }

    [Fact]
    public void Add_WithRelatedOrder_KeepsTheLink()
    {
        // Arrange
        var repository = CreateRepository();
        var earlier = TestData.NewOrder();
        var order = TestData.NewOrder(earlier.CustomerId, Examples.OtherWorkDescription);
        order.RelatedOrderId = earlier.Id;

        // Act
        repository.Add(earlier);
        repository.Add(order);

        // Assert
        Assert.Equal(earlier.Id, Reopen(repository).GetById(order.Id)!.RelatedOrderId);
    }

    [Fact]
    public void HasPayment_RegisteredReference_ReturnsTrueOnlyForThatReference()
    {
        // Arrange: a new reference each time, because the EF tests share one database
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        var reference = $"TX-{Guid.NewGuid():N}";
        order.Payments.Add(new Payment { Id = Guid.NewGuid(), Amount = Examples.PaymentAmount, TransactionReference = reference });
        repository.Add(order);

        // Act
        var registered = Reopen(repository).HasPayment(reference);
        var other = Reopen(repository).HasPayment($"TX-{Guid.NewGuid():N}");

        // Assert
        Assert.True(registered);
        Assert.False(other);
    }

    [Fact]
    public void Add_OrderWithLines_ReadsTheLinesBack()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        order.Lines.Add(new OrderLine { Id = Guid.NewGuid(), ProductId = ProductCatalog.ShortenTrousers.Id, Description = ProductCatalog.ShortenTrousers.Name, Quantity = 2, UnitPrice = ProductCatalog.ShortenTrousers.Price });

        // Act
        repository.Add(order);

        // Assert
        var line = Assert.Single(Reopen(repository).GetById(order.Id)!.Lines);
        Assert.Equal(ProductCatalog.ShortenTrousers.Id, line.ProductId);
        Assert.Equal(2 * ProductCatalog.ShortenTrousers.Price, line.LineTotal);
    }

    [Fact]
    public void Add_TwoOrders_GetIncreasingNumbers()
    {
        // Arrange
        var repository = CreateRepository();
        var first = TestData.NewOrder();
        var second = TestData.NewOrder();

        // Act
        repository.Add(first);
        repository.Add(second);

        // Assert: the database is shared by the tests in the class, so only the step from one number to the next is known
        Assert.True(first.OrderNumber >= Examples.FirstOrderNumber);
        Assert.Equal(first.OrderNumber + 1, second.OrderNumber);
    }

    [Fact]
    public void GetByNumber_ExistingNumber_ReturnsTheOrder()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);

        // Act
        var found = Reopen(repository).GetByNumber(order.OrderNumber);

        // Assert
        Assert.Equal(order.Id, found?.Id);
    }

    [Fact]
    public void Add_OrderWithDueDate_SavesIt()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        order.DueDate = new DateOnly(2026, 11, 9);

        // Act
        repository.Add(order);

        // Assert
        Assert.Equal(new DateOnly(2026, 11, 9), Reopen(repository).GetById(order.Id)!.DueDate);
    }

    [Fact]
    public void GetAll_SortNewest_ReturnsTheNewestFirst()
    {
        // Arrange: one customer's orders, so the other tests' orders in the database do not count
        var repository = CreateRepository();
        var customerId = Guid.NewGuid();
        var older = TestData.NewOrder(customerId);
        older.CreatedAt = new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);
        var newer = TestData.NewOrder(customerId);
        newer.CreatedAt = older.CreatedAt.AddHours(1);
        repository.Add(older);
        repository.Add(newer);

        // Act
        var found = Reopen(repository).GetAll(new OrderFilter(CustomerId: customerId, Sort: OrderSort.Newest));

        // Assert
        Assert.Equal(new[] { newer.Id, older.Id }, found.Select(o => o.Id));
    }

    [Fact]
    public void GetAll_SortDueDate_LeavesOutDeliveredAndPutsNoDueDateLast()
    {
        // Arrange: one customer's orders: two with a due date, one without, and one that is Delivered
        var repository = CreateRepository();
        var customerId = Guid.NewGuid();
        var later = TestData.NewOrder(customerId);
        later.DueDate = new DateOnly(2026, 11, 20);
        var sooner = TestData.NewOrder(customerId);
        sooner.DueDate = new DateOnly(2026, 11, 10);
        var withoutDueDate = TestData.NewOrder(customerId);
        var delivered = TestData.NewOrder(customerId);
        delivered.Status = OrderStatus.Delivered;
        delivered.DueDate = new DateOnly(2026, 11, 5);
        foreach (var order in new[] { later, sooner, withoutDueDate, delivered })
        {
            repository.Add(order);
        }

        // Act
        var found = Reopen(repository).GetAll(new OrderFilter(CustomerId: customerId, Sort: OrderSort.DueDate));

        // Assert
        Assert.Equal(new[] { sooner.Id, later.Id, withoutDueDate.Id }, found.Select(o => o.Id));
    }

    [Fact]
    public void GetAll_ReadyForPickupBefore_ReturnsOnlyTheOlderOnes()
    {
        // Arrange: one customer's orders: one ready for a long time, and one ready later
        var repository = CreateRepository();
        var customerId = Guid.NewGuid();
        var waiting = TestData.NewOrder(customerId);
        waiting.ReadyForPickupAt = new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);
        var recent = TestData.NewOrder(customerId);
        recent.ReadyForPickupAt = waiting.ReadyForPickupAt.Value.AddDays(15);
        repository.Add(waiting);
        repository.Add(recent);

        // Act
        var found = Reopen(repository).GetAll(new OrderFilter(CustomerId: customerId, ReadyForPickupBefore: waiting.ReadyForPickupAt.Value.AddDays(1)));

        // Assert
        Assert.Equal(waiting.Id, Assert.Single(found).Id);
    }

    [Fact]
    public void GetWithFittingsBetween_ThePeriod_ReturnsOnlyTheOrdersWithAFittingInIt()
    {
        // Arrange: a fitting in the period, and one a day later
        var repository = CreateRepository();
        var start = new DateTimeOffset(2031, 1, 6, 0, 0, 0, TimeSpan.Zero);
        var inside = TestData.NewOrder();
        inside.Fittings.Add(new FittingAppointment { Id = Guid.NewGuid(), ScheduledAt = start.AddHours(10) });
        var outside = TestData.NewOrder();
        outside.Fittings.Add(new FittingAppointment { Id = Guid.NewGuid(), ScheduledAt = start.AddDays(1).AddHours(10) });
        repository.Add(inside);
        repository.Add(outside);

        // Act
        var found = Reopen(repository).GetWithFittingsBetween(start, start.AddDays(1));

        // Assert
        Assert.Contains(found, o => o.Id == inside.Id);
        Assert.DoesNotContain(found, o => o.Id == outside.Id);
    }

    [Fact]
    public void Update_AssignedEmployee_SavesIt()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);
        var employee = TestData.NewEmployee(Roles.Workshop);

        // Act
        order.AssignedEmployeeId = employee.Id;
        order.AssignedEmployeeName = employee.DisplayName;
        repository.Update(order);

        // Assert
        var stored = Reopen(repository).GetById(order.Id)!;
        Assert.Equal(employee.Id, stored.AssignedEmployeeId);
        Assert.Equal(Examples.EmployeeDisplayName, stored.AssignedEmployeeName);
    }

    [Fact]
    public void GetAll_AssignedEmployee_ReturnsOnlyTheirOrders()
    {
        // Arrange: an order the employee has, and one nobody has
        var repository = CreateRepository();
        var employeeId = Guid.NewGuid();
        var mine = TestData.NewOrder();
        mine.AssignedEmployeeId = employeeId;
        repository.Add(mine);
        repository.Add(TestData.NewOrder());

        // Act
        var found = Reopen(repository).GetAll(new OrderFilter(AssignedEmployeeId: employeeId));

        // Assert
        Assert.Equal(mine.Id, Assert.Single(found).Id);
    }

    [Fact]
    public void Update_LineAddedDuringTheWork_SavesItWithTheRequest()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);
        var requestId = Guid.NewGuid();

        // Act
        order.Lines.Add(new OrderLine { Id = Guid.NewGuid(), ProductId = ProductCatalog.SewOnSilverButtons.Id, Description = ProductCatalog.SewOnSilverButtons.Name, Quantity = 1, UnitPrice = ProductCatalog.SewOnSilverButtons.Price, DecisionRequestId = requestId });
        repository.Update(order);

        // Assert
        var stored = Reopen(repository).GetById(order.Id)!;
        Assert.Equal(requestId, Assert.Single(stored.Lines).DecisionRequestId);
        Assert.Equal(Examples.AgreedPrice + ProductCatalog.SewOnSilverButtons.Price, stored.CurrentAgreedPrice);
    }

    [Fact]
    public void Add_StatusChangedEntry_SavesTheStatusBeforeAndAfter()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        var entry = OrderHistoryEntry.By(TestData.NewEmployee());
        entry.Type = ActivityType.StatusChanged;
        entry.OccurredAt = new DateTimeOffset(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);
        entry.FromStatus = OrderStatus.Submitted;
        entry.ToStatus = OrderStatus.InProgress;
        order.History.Add(entry);

        // Act
        repository.Add(order);

        // Assert
        var stored = Assert.Single(Reopen(repository).GetById(order.Id)!.History);
        Assert.Equal(OrderStatus.Submitted, stored.FromStatus);
        Assert.Equal(OrderStatus.InProgress, stored.ToStatus);
    }

    [Fact]
    public void Update_QueuedMessage_SavesItsAddress()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);
        var message = TestData.NewCommunication(CommunicationChannel.SMS, CommunicationDirection.Outgoing, CommunicationOutcome.Queued);
        message.Address = Examples.CustomerPhone;

        // Act
        order.Communications.Add(message);
        repository.Update(order);

        // Assert
        var stored = Assert.Single(Reopen(repository).GetById(order.Id)!.Communications);
        Assert.Equal(CommunicationOutcome.Queued, stored.Outcome);
        Assert.Equal(Examples.CustomerPhone, stored.Address);
    }

    [Fact]
    public void GetWithQueuedMessages_OneQueuedOneSent_ReturnsOnlyTheQueued()
    {
        // Arrange. Other tests in the class can have queued messages in the same database, so the test looks for its own ids.
        var repository = CreateRepository();
        var queued = TestData.NewOrder();
        queued.Communications.Add(TestData.NewCommunication(CommunicationChannel.SMS, CommunicationDirection.Outgoing, CommunicationOutcome.Queued));
        var sent = TestData.NewOrder();
        sent.Communications.Add(TestData.NewCommunication(CommunicationChannel.SMS, CommunicationDirection.Outgoing, CommunicationOutcome.Sent));
        repository.Add(queued);
        repository.Add(sent);

        // Act
        var found = Reopen(repository).GetWithQueuedMessages().Select(o => o.Id).ToList();

        // Assert
        Assert.Contains(queued.Id, found);
        Assert.DoesNotContain(sent.Id, found);
    }

    [Fact]
    public void FindByMessageId_KnownMessage_ReturnsItsOrder()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        var message = TestData.NewCommunication(CommunicationChannel.Email, CommunicationDirection.Outgoing, CommunicationOutcome.Sent);
        order.Communications.Add(message);
        repository.Add(order);

        // Act
        var found = Reopen(repository).FindByMessageId(message.Id);

        // Assert
        Assert.Equal(order.Id, found?.Id);
    }

    [Fact]
    public void FindByProviderMessageId_RecordedReply_ReturnsItsOrder()
    {
        // Arrange: a reply with an id of its own, because the database is shared by the tests in the class
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        var reply = TestData.NewCommunication(CommunicationChannel.SMS);
        reply.ProviderMessageId = $"SM-{Guid.NewGuid():N}";
        order.Communications.Add(reply);
        repository.Add(order);

        // Act
        var found = Reopen(repository).FindByProviderMessageId(reply.ProviderMessageId);

        // Assert
        Assert.Equal(order.Id, found?.Id);
    }

    [Fact]
    public void Update_NewMeasurement_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);

        // Act
        order.Measurements.Add(new Measurement { Id = Guid.NewGuid(), Name = Examples.MeasurementName, ValueCm = Examples.MeasurementValue, TakenAt = DateTimeOffset.UtcNow });
        repository.Update(order);

        // Assert
        var stored = Assert.Single(Reopen(repository).GetById(order.Id)!.Measurements);
        Assert.Equal(Examples.MeasurementValue, stored.ValueCm);
    }

    [Fact]
    public void Update_NewSignature_IsStoredWithThePicture()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);
        var picture = Convert.FromBase64String(Examples.SignaturePng);

        // Act
        order.Signatures.Add(new OrderSignature { Id = Guid.NewGuid(), SignerName = Examples.CustomerName, SignedAt = DateTimeOffset.UtcNow, SignedText = "Ordrebekreftelse", Image = picture });
        repository.Update(order);

        // Assert
        var stored = Assert.Single(Reopen(repository).GetById(order.Id)!.Signatures);
        Assert.Equal(picture, stored.Image);
        Assert.Equal(Examples.CustomerName, stored.SignerName);
    }

    [Fact]
    public void Update_NewInvoiceAndItsPayment_AreStored()
    {
        // Arrange. The reference is new every time, because the database is shared by the tests in the class.
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(), InvoiceNumber = "1001-1", Description = Examples.InvoiceDescription, Amount = Examples.InvoiceAmount,
            IssuedAt = DateTimeOffset.UtcNow, DueDate = new DateOnly(2026, 12, 18), Status = InvoiceStatus.Paid, PaidAt = DateTimeOffset.UtcNow
        };

        // Act
        order.Invoices.Add(invoice);
        order.Payments.Add(new Payment { Id = Guid.NewGuid(), Amount = Examples.InvoiceAmount, TransactionReference = $"TX-{Guid.NewGuid()}", InvoiceId = invoice.Id, PaidAt = DateTimeOffset.UtcNow });
        repository.Update(order);

        // Assert
        var stored = Reopen(repository).GetById(order.Id)!;
        Assert.Equal(InvoiceStatus.Paid, Assert.Single(stored.Invoices).Status);
        Assert.Equal(invoice.Id, Assert.Single(stored.Payments).InvoiceId);
    }

    [Fact]
    public void GetAll_SortDueDate_LeavesOutCancelled()
    {
        // Arrange: one customer's orders: one with a due date, and one cancelled
        var repository = CreateRepository();
        var customerId = Guid.NewGuid();
        var open = TestData.NewOrder(customerId);
        open.DueDate = new DateOnly(2026, 11, 20);
        var cancelled = TestData.NewOrder(customerId);
        cancelled.Status = OrderStatus.Cancelled;
        cancelled.DueDate = new DateOnly(2026, 11, 5);
        repository.Add(open);
        repository.Add(cancelled);

        // Act
        var found = Reopen(repository).GetAll(new OrderFilter(CustomerId: customerId, Sort: OrderSort.DueDate));

        // Assert: the most urgent work, so not the cancelled ones
        Assert.Equal(new[] { open.Id }, found.Select(o => o.Id));
    }

    [Fact]
    public void Update_NewTimer_IsStored()
    {
        // Arrange
        var repository = CreateRepository();
        var order = TestData.NewOrder();
        repository.Add(order);
        var startedAt = new DateTimeOffset(2026, 11, 4, 10, 0, 0, TimeSpan.Zero);

        // Act: 50 minutes of work by the hour
        order.Timers.Add(new WorkTimer
        {
            Id = Guid.NewGuid(),
            ProductId = ProductCatalog.TailoringByTheHour.Id,
            ProductName = ProductCatalog.TailoringByTheHour.Name,
            PricePerHour = ProductCatalog.TailoringByTheHour.Price,
            StartedAt = startedAt,
            StoppedAt = startedAt.AddMinutes(50)
        });
        repository.Update(order);

        // Assert
        var timer = Assert.Single(Reopen(repository).GetById(order.Id)!.Timers);
        Assert.Equal(ProductCatalog.TailoringByTheHour.Price, timer.PricePerHour);
        Assert.Equal(startedAt.AddMinutes(50), timer.StoppedAt);
    }
}

// The contract tests against FakeOrderRepository, the list in memory the other tests use.
public class FakeOrderRepositoryTests : OrderRepositoryContractTests
{
    protected override IOrderRepository CreateRepository() => new FakeOrderRepository();
}
