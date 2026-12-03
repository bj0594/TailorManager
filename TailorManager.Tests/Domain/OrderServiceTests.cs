using TailorManager.Core;

namespace TailorManager.Tests;

// OrderService with fake repositories: creating, listing, starting and finishing an order, and the rules every action has.
// The tests are split like OrderService: the other parts are in OrderServiceTests.<Feature>.cs.
public partial class OrderServiceTests
{
    // The services with fake repositories, a customer and an employee ready to use (TestData/FakeServices.cs).
    private readonly FakeServices _app = new();
    private readonly OrderService _service;

    public OrderServiceTests()
    {
        _service = _app.Orders;
    }

    [Fact]
    public void AddOrder_ValidInput_ReturnsTheOrder()
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act
        var order = _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(Examples.AgreedPrice), null, null, _app.Employee);

        // Assert
        Assert.Equal(Examples.WorkDescription, order.WorkDescription);
        Assert.Equal(Examples.AgreedPrice, order.InitialAgreedPrice);
        Assert.Equal(OrderStatus.Submitted, order.Status);
        Assert.Equal(ActivityType.OrderCreated, Assert.Single(order.History).Type);
    }

    [Fact]
    public void AddOrder_WithEmployee_StoresTheEmployeeInTheHistory()
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act
        var order = _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(Examples.AgreedPrice), null, null, _app.Employee);

        // Assert
        Assert.Equal(Examples.EmployeeDisplayName, order.History.First().ActorDisplayName);
    }

    [Fact]
    public void GetOrder_ExistingId_ReturnsThatOrder()
    {
        // Arrange
        _app.AddOrder(workDescription: Examples.OtherWorkDescription);
        var order = _app.AddOrder();

        // Act
        var found = _service.GetOrder(order.Id);

        // Assert
        Assert.Equal(order.Id, found.Id);
    }

    [Fact]
    public void StartOrder_ExistingOrder_SetsInProgress()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act
        _service.StartOrder(order.Id, _app.Employee);

        // Assert
        Assert.Equal(OrderStatus.InProgress, _service.GetOrder(order.Id).Status);
    }

    [Fact]
    public void StartOrder_ExistingOrder_AddsStatusChangedEntry()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act
        var result = _service.StartOrder(order.Id, _app.Employee);

        // Assert
        var entry = Assert.Single(result.History, h => h.Type == ActivityType.StatusChanged);
        Assert.Equal(Examples.EmployeeDisplayName, entry.ActorDisplayName);
    }

    [Fact]
    public void StartOrder_NotSubmitted_ThrowsInvalidOrderStatusException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act + Assert
        Assert.Throws<InvalidOrderStatusException>(() => _service.StartOrder(order.Id, _app.Employee));
    }

    [Fact]
    public void AddWorkNote_OrderInProgress_AddsWorkNote()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        _service.AddWorkNote(order.Id, Examples.WorkNote, _app.Employee);

        // Assert
        var entry = Assert.Single(_service.GetOrder(order.Id).History, h => h.Type == ActivityType.WorkNoteAdded);
        Assert.Equal(Examples.WorkNote, entry.Note);
    }

    [Fact]
    public void MarkReadyForPickup_OrderInProgress_SetsReadyForPickup()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var result = _service.MarkReadyForPickup(order.Id, _app.Employee);

        // Assert
        Assert.Equal(OrderStatus.ReadyForPickup, result.Status);
        Assert.Equal(2, result.History.Count(h => h.Type == ActivityType.StatusChanged));
        Assert.Single(result.History, h => h.Type == ActivityType.NotificationRequested);
    }

    // Nothing is paid yet, so the balance is the agreed price: zero for a free order (§4 Calculated values).
    public static TheoryData<decimal> AgreedPrices => new() { 0m, Examples.AgreedPrice };

    [Theory]
    [MemberData(nameof(AgreedPrices))]
    public void AddOrder_NothingPaid_OutstandingBalanceIsTheAgreedPrice(decimal agreedPrice)
    {
        // Act
        var order = _app.AddOrder(agreedPrice: agreedPrice);

        // Assert
        Assert.Equal(agreedPrice, order.OutstandingBalance);
    }

    [Fact]
    public void ListOrders_NoFilter_ReturnsAll()
    {
        // Arrange
        _app.AddOrder();
        _app.AddOrder();

        // Act
        var result = _service.ListOrders(new OrderFilter());

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void ListOrders_WithStatus_ReturnsOnlyMatching()
    {
        // Arrange
        _app.AddOrderInProgress();
        _app.AddOrder();

        // Act
        var result = _service.ListOrders(new OrderFilter(Status: OrderStatus.InProgress));

        // Assert
        var found = Assert.Single(result);
        Assert.Equal(OrderStatus.InProgress, found.Status);
    }

    [Fact]
    public void ListOrders_WithCustomerId_ReturnsOnlyMatching()
    {
        // Arrange
        var customer = _app.AddCustomer();
        _app.AddOrder(customer.Id);
        _app.AddOrder();

        // Act
        var result = _service.ListOrders(new OrderFilter(CustomerId: customer.Id));

        // Assert
        var found = Assert.Single(result);
        Assert.Equal(customer.Id, found.CustomerId);
    }

    [Fact]
    public void GetOrder_TwoActions_ReturnsTheHistoryOldestFirstWithTheTime()
    {
        // Arrange: the order is made now, and started an hour later
        var createdAt = _app.Clock.Now;
        var order = _app.AddOrder();
        _app.Clock.Advance(TimeSpan.FromHours(1));
        _service.StartOrder(order.Id, _app.Employee);

        // Act
        var found = _service.GetOrder(order.Id);

        // Assert
        Assert.Collection(found.History,
            entry =>
            {
                Assert.Equal(ActivityType.OrderCreated, entry.Type);
                Assert.Equal(createdAt, entry.OccurredAt);
            },
            entry =>
            {
                Assert.Equal(ActivityType.StatusChanged, entry.Type);
                Assert.Equal(createdAt.AddHours(1), entry.OccurredAt);
            });
    }

    [Fact]
    public void AddOrder_EarlierOrderFromTheSameCustomer_LinksIt()
    {
        // Arrange: a repair of an earlier order
        var earlier = _app.AddOrder();

        // Act
        var order = _service.AddOrder(earlier.CustomerId, OrderType.Repair, Examples.OtherWorkDescription, TestData.ManualLine(Examples.AgreedPrice), earlier.Id, null, _app.Employee);

        // Assert
        Assert.Equal(earlier.Id, _service.GetOrder(order.Id).RelatedOrderId);
    }

    [Fact]
    public void AddWorkNote_NotInProgress_ThrowsInvalidOrderStatusException()
    {
        // Arrange: a Submitted order
        var order = _app.AddOrder();

        // Act + Assert
        var error = Assert.Throws<InvalidOrderStatusException>(() => _service.AddWorkNote(order.Id, Examples.WorkNote, _app.Employee));
        Assert.Equal("The order is not in progress.", error.Message);
    }

    [Fact]
    public void MarkReadyForPickup_NotInProgress_ThrowsInvalidOrderStatusException()
    {
        // Arrange: a Submitted order
        var order = _app.AddOrder();

        // Act + Assert
        var error = Assert.Throws<InvalidOrderStatusException>(() => _service.MarkReadyForPickup(order.Id, _app.Employee));
        Assert.Equal("The order is not in progress.", error.Message);
    }

    [Theory]
    [InlineData("StartOrder")]
    [InlineData("AddWorkNote")]
    [InlineData("MarkReadyForPickup")]
    [InlineData("RequestCustomerDecision")]
    [InlineData("ScheduleFitting")]
    [InlineData("CompleteFitting")]
    [InlineData("RegisterPayment")]
    [InlineData("MarkDelivered")]
    [InlineData("AssignToMe")]
    public void OrderAction_DeliveredOrder_ThrowsInvalidOrderStatusException(string action)
    {
        // Arrange: a free order that is delivered
        var order = _app.AddOrderReadyForPickup(agreedPrice: 0m);
        _service.MarkDelivered(order.Id, _app.Employee);
        var employee = _app.Employee;
        Action act = action switch
        {
            "StartOrder" => () => _service.StartOrder(order.Id, employee),
            "AddWorkNote" => () => _service.AddWorkNote(order.Id, Examples.WorkNote, employee),
            "MarkReadyForPickup" => () => _service.MarkReadyForPickup(order.Id, employee),
            "RequestCustomerDecision" => () => _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, employee),
            "ScheduleFitting" => () => _service.ScheduleFitting(order.Id, _app.Clock.Now.AddDays(2), employee),
            "CompleteFitting" => () => _service.CompleteFitting(order.Id, Guid.NewGuid(), Examples.FittingOutcome, employee),
            "RegisterPayment" => () => _service.RegisterPayment(order.Id, 0m, Examples.TransactionReference, employee),
            "AssignToMe" => () => _service.AssignToMe(order.Id, employee),
            _ => () => _service.MarkDelivered(order.Id, employee)
        };

        // Act + Assert
        Assert.Throws<InvalidOrderStatusException>(act);
    }

    [Fact]
    public void AddOrder_EarlierOrderFromAnotherCustomer_ThrowsInvalidOperationException()
    {
        // Arrange: an order for another customer
        var otherCustomersOrder = _app.AddOrder();
        var customer = _app.AddCustomer(Examples.OtherCustomerName);

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(() =>
            _service.AddOrder(customer.Id, OrderType.Repair, Examples.OtherWorkDescription, TestData.ManualLine(Examples.AgreedPrice), otherCustomersOrder.Id, null, _app.Employee));
        Assert.Equal("The earlier order belongs to another customer.", error.Message);
    }

    [Fact]
    public void AddOrder_NegativePrice_ThrowsArgumentException()
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(-1m), null, null, _app.Employee));
        Assert.Equal("The price cannot be negative.", error.Message);
    }

    [Fact]
    public void AddOrder_EmptyWorkDescription_ThrowsArgumentException()
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() =>
            _service.AddOrder(customer.Id, OrderType.NewGarment, "", TestData.ManualLine(Examples.AgreedPrice), null, null, _app.Employee));
        Assert.Equal("The work description is required.", error.Message);
    }

    [Fact]
    public void AddWorkNote_EmptyNote_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() => _service.AddWorkNote(order.Id, "", _app.Employee));
        Assert.Equal("The note is required.", error.Message);
    }

    [Fact]
    public void AddOrder_UnknownCustomer_ThrowsCustomerNotFoundException()
    {
        // Act + Assert
        Assert.Throws<CustomerNotFoundException>(() =>
            _service.AddOrder(Guid.NewGuid(), OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(Examples.AgreedPrice), null, null, _app.Employee));
        Assert.Empty(_service.ListOrders());
    }

    [Fact]
    public void AddOrder_UnknownEarlierOrder_ThrowsOrderNotFoundException()
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act + Assert
        Assert.Throws<OrderNotFoundException>(() =>
            _service.AddOrder(customer.Id, OrderType.Repair, Examples.WorkDescription, TestData.ManualLine(Examples.AgreedPrice), Guid.NewGuid(), null, _app.Employee));
    }

    [Fact]
    public void GetOrder_UnknownId_ThrowsOrderNotFoundException()
    {
        // Act + Assert
        Assert.Throws<OrderNotFoundException>(() => _service.GetOrder(Guid.NewGuid()));
    }

    [Theory]
    [InlineData("GetOrder")]
    [InlineData("StartOrder")]
    [InlineData("AddWorkNote")]
    [InlineData("MarkReadyForPickup")]
    [InlineData("RequestCustomerDecision")]
    [InlineData("RecordCustomerDecision")]
    [InlineData("ScheduleFitting")]
    [InlineData("CompleteFitting")]
    [InlineData("RecordCommunication")]
    [InlineData("RecordInitialApproval")]
    [InlineData("RecordInspectionFeeAgreement")]
    [InlineData("RegisterPayment")]
    [InlineData("MarkDelivered")]
    [InlineData("AssignToMe")]
    [InlineData("SendMessage")]
    public void OrderAction_UnknownOrder_ThrowsOrderNotFoundException(string action)
    {
        // Arrange: an id that is not an order
        var id = Guid.NewGuid();
        var employee = _app.Employee;
        Action act = action switch
        {
            "GetOrder" => () => _service.GetOrder(id),
            "StartOrder" => () => _service.StartOrder(id, employee),
            "AddWorkNote" => () => _service.AddWorkNote(id, Examples.WorkNote, employee),
            "MarkReadyForPickup" => () => _service.MarkReadyForPickup(id, employee),
            "RequestCustomerDecision" => () => _service.RequestCustomerDecision(id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, employee),
            "RecordCustomerDecision" => () => _service.RecordCustomerDecision(id, Guid.NewGuid(), Guid.NewGuid(), true, employee),
            "ScheduleFitting" => () => _service.ScheduleFitting(id, _app.Clock.Now.AddDays(2), employee),
            "CompleteFitting" => () => _service.CompleteFitting(id, Guid.NewGuid(), Examples.FittingOutcome, employee),
            "RecordCommunication" => () => _service.RecordCommunication(id, TestData.NewCommunication(), employee),
            "RecordInitialApproval" => () => _service.RecordInitialApproval(id, ApprovalMethod.SignedForm, Examples.ApprovalDocumentReference, employee),
            "RecordInspectionFeeAgreement" => () => _service.RecordInspectionFeeAgreement(id, Examples.InspectionFeeAmount, Examples.InspectionFeeDocumentReference, employee),
            "RegisterPayment" => () => _service.RegisterPayment(id, Examples.PaymentAmount, Examples.TransactionReference, employee),
            "AssignToMe" => () => _service.AssignToMe(id, employee),
            "SendMessage" => () => _service.SendMessage(id, CommunicationChannel.SMS, Examples.MessageContent, employee),
            _ => () => _service.MarkDelivered(id, employee)
        };

        // Act + Assert
        Assert.Throws<OrderNotFoundException>(act);
    }

    [Fact]
    public void AddOrder_ValidInput_SetsCreatedAtToNow()
    {
        // Arrange
        var customer = _app.AddCustomer();

        // Act
        var order = _service.AddOrder(customer.Id, OrderType.NewGarment, Examples.WorkDescription, TestData.ManualLine(Examples.AgreedPrice), null, null, _app.Employee);

        // Assert
        Assert.Equal(_app.Clock.Now, order.CreatedAt);
    }
}
