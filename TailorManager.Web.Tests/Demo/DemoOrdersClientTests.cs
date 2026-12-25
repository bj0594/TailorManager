using System.Net;
using TailorManager.Core;
using TailorManager.Web.Api;
using TailorManager.Web.Demo;

namespace TailorManager.Web.Tests;

// The orders without the API, through OrderService in the demo shop. Each test logs in as the part that does the action:
// Kari at the front desk, or Ola in the workshop.
public class DemoOrdersClientTests : DemoTestBase
{
    private readonly DemoOrdersClient _client;

    public DemoOrdersClientTests()
    {
        _client = new DemoOrdersClient(_shop, _tokens);
    }

    [Fact]
    public async Task ListOrdersAsync_Status_ReturnsOnlyThose()
    {
        // Arrange
        AddOrder();
        var started = AddStartedOrder();
        LogIn(_ola);

        // Act
        var orders = await _client.ListOrdersAsync(status: "InProgress");

        // Assert
        Assert.Equal(started.Id, Assert.Single(orders).Id);
    }

    [Fact]
    public async Task ListFittingsAsync_FittingToday_ReturnsIt()
    {
        // Arrange
        var order = AddStartedOrder();
        _shop.Orders.ScheduleFitting(order.Id, DateTimeOffset.UtcNow.AddHours(2), _ola);
        LogIn(_kari);

        // Act
        var fittings = await _client.ListFittingsAsync(DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1));

        // Assert
        Assert.Equal(order.OrderNumber, Assert.Single(fittings).OrderNumber);
    }

    [Fact]
    public async Task GetQueueSummaryAsync_OneSubmitted_CountsIt()
    {
        // Arrange
        AddOrder();
        LogIn(_ola);

        // Act
        var queues = await _client.GetQueueSummaryAsync();

        // Assert
        Assert.Equal(1, queues.Single(q => q.Status == "Submitted").Payable);
    }

    [Fact]
    public async Task GetOrderByNumberAsync_Known_ReturnsIt()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_kari);

        // Act
        var found = await _client.GetOrderByNumberAsync(order.OrderNumber);

        // Assert
        Assert.Equal(order.Id, found.Id);
    }

    [Fact]
    public async Task GetOrderByNumberAsync_Unknown_ThrowsNotFound()
    {
        // Arrange
        LogIn(_kari);

        // Act
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => _client.GetOrderByNumberAsync(9999));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task GetOrderAsync_Known_ReturnsItWithTheLines()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_ola);

        // Act
        var found = await _client.GetOrderAsync(order.Id);

        // Assert
        Assert.Equal("Shorten the skirt", Assert.Single(found.Lines!).Description);
    }

    [Fact]
    public async Task CreateOrderAsync_ManualLine_IsSubmitted()
    {
        // Arrange
        var anna = AddCustomer();
        LogIn(_kari);

        // Act
        var order = await _client.CreateOrderAsync(anna.Id, "Repair", "Shorten the skirt 3 cm", [new NewOrderLineInput(null, "Shorten the skirt", 1, 650m)]);

        // Assert
        Assert.Equal("Submitted", order.Status);
        Assert.Equal(650m, order.InitialAgreedPrice);
    }

    [Fact]
    public async Task StartWorkAsync_Submitted_IsInProgress()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_ola);

        // Act
        await _client.StartWorkAsync(order.Id);

        // Assert
        Assert.Equal(OrderStatus.InProgress, Reload(order).Status);
    }

    [Fact]
    public async Task AddWorkNoteAsync_InProgress_IsInTheHistory()
    {
        // Arrange
        var order = AddStartedOrder();
        LogIn(_ola);

        // Act
        await _client.AddWorkNoteAsync(order.Id, "The hem is pinned.");

        // Assert
        Assert.Contains(Reload(order).History, h => h.Type == ActivityType.WorkNoteAdded && h.Note == "The hem is pinned.");
    }

    [Fact]
    public async Task MarkReadyForPickupAsync_InProgress_IsReady()
    {
        // Arrange
        var order = AddStartedOrder();
        LogIn(_ola);

        // Act
        await _client.MarkReadyForPickupAsync(order.Id);

        // Assert
        Assert.Equal(OrderStatus.ReadyForPickup, Reload(order).Status);
    }

    [Fact]
    public async Task RequestCustomerDecisionAsync_InProgress_WaitsForTheCustomer()
    {
        // Arrange
        var order = AddStartedOrder();
        LogIn(_ola);

        // Act
        await _client.RequestCustomerDecisionAsync(order.Id, "Add a lining", 300m);

        // Assert
        Assert.Equal(OrderStatus.WaitingForCustomer, Reload(order).Status);
    }

    [Fact]
    public async Task RecordCustomerDecisionAsync_Approved_AddsTheChange()
    {
        // Arrange
        var order = AddStartedOrder();
        _shop.Orders.RequestCustomerDecision(order.Id, "Add a lining", 300m, null, _ola);
        var request = Reload(order).CustomerDecisionRequests.Single();
        var answer = new CommunicationEntry
        {
            Channel = CommunicationChannel.SMS,
            Direction = CommunicationDirection.Incoming,
            Source = CommunicationSource.Customer,
            Content = "Yes, add it.",
            Outcome = CommunicationOutcome.Received,
            OccurredAt = DateTimeOffset.UtcNow
        };
        _shop.Orders.RecordCommunication(order.Id, answer, _ola);
        LogIn(_ola);

        // Act
        await _client.RecordCustomerDecisionAsync(order.Id, request.Id, answer.Id, approved: true);

        // Assert
        var after = Reload(order);
        Assert.Equal(OrderStatus.InProgress, after.Status);
        Assert.Equal(950m, after.CurrentAgreedPrice);
    }

    [Fact]
    public async Task ScheduleFittingAsync_InProgress_WaitsForTheFitting()
    {
        // Arrange
        var order = AddStartedOrder();
        LogIn(_ola);

        // Act
        await _client.ScheduleFittingAsync(order.Id, DateTimeOffset.UtcNow.AddDays(1));

        // Assert
        Assert.Equal(OrderStatus.WaitingForFitting, Reload(order).Status);
    }

    [Fact]
    public async Task CompleteFittingAsync_Scheduled_IsBackInProgress()
    {
        // Arrange
        var order = AddStartedOrder();
        _shop.Orders.ScheduleFitting(order.Id, DateTimeOffset.UtcNow.AddDays(1), _ola);
        var fitting = Reload(order).Fittings.Single();
        LogIn(_ola);

        // Act
        await _client.CompleteFittingAsync(order.Id, fitting.Id, "Fits well.");

        // Assert
        Assert.Equal(OrderStatus.InProgress, Reload(order).Status);
    }

    [Fact]
    public async Task RecordCommunicationAsync_IncomingSms_IsOnTheOrder()
    {
        // Arrange
        var order = AddStartedOrder();
        LogIn(_ola);

        // Act
        await _client.RecordCommunicationAsync(order.Id, new CommunicationInput("SMS", "Incoming", "Customer", "Yes, go ahead.", "Received", DateTimeOffset.UtcNow));

        // Assert
        Assert.Contains(Reload(order).Communications, c => c.Content == "Yes, go ahead." && c.Direction == CommunicationDirection.Incoming);
    }

    [Fact]
    public async Task RecordInitialApprovalAsync_SignedForm_IsRecorded()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_kari);

        // Act
        await _client.RecordInitialApprovalAsync(order.Id, "SignedForm", "FORM-1001");

        // Assert
        Assert.Equal("FORM-1001", Assert.Single(Reload(order).CustomerApprovals).DocumentReference);
    }

    [Fact]
    public async Task RecordInspectionFeeAgreementAsync_Amount_IsRecorded()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_kari);

        // Act
        await _client.RecordInspectionFeeAgreementAsync(order.Id, 500m, "FORM-1001");

        // Assert
        Assert.Equal(500m, Assert.Single(Reload(order).CustomerApprovals).ApprovedAmount);
    }

    [Fact]
    public async Task RegisterPaymentAsync_FullAmount_IsDelivered()
    {
        // Arrange
        var order = AddStartedOrder();
        _shop.Orders.MarkReadyForPickup(order.Id, _ola);
        LogIn(_kari);

        // Act
        await _client.RegisterPaymentAsync(order.Id, 650m, "TX-1001");

        // Assert
        Assert.Equal(OrderStatus.Delivered, Reload(order).Status);
    }

    [Fact]
    public async Task MarkDeliveredAsync_NothingToPay_IsDelivered()
    {
        // Arrange
        var order = AddStartedOrder(price: 0m);
        _shop.Orders.MarkReadyForPickup(order.Id, _ola);
        LogIn(_kari);

        // Act
        await _client.MarkDeliveredAsync(order.Id);

        // Assert
        Assert.Equal(OrderStatus.Delivered, Reload(order).Status);
    }

    [Fact]
    public async Task AssignToMeAsync_NobodyHasIt_IsMine()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_ola);

        // Act
        await _client.AssignToMeAsync(order.Id);

        // Assert
        Assert.Equal(_ola.Id, Reload(order).AssignedEmployeeId);
    }

    [Fact]
    public async Task SendMessageAsync_Sms_IsQueued()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_kari);

        // Act
        await _client.SendMessageAsync(order.Id, "SMS", "Your skirt is ready on Friday.");

        // Assert
        Assert.Contains(Reload(order).Communications, c => c.Content == "Your skirt is ready on Friday." && c.Outcome == CommunicationOutcome.Queued);
    }

    [Fact]
    public async Task RecordMeasurementAsync_Value_IsOnTheOrder()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_kari);

        // Act
        await _client.RecordMeasurementAsync(order.Id, "Livvidde", 76m);

        // Assert
        Assert.Equal(76m, Assert.Single(Reload(order).Measurements).ValueCm);
    }

    [Fact]
    public async Task SignAsync_Png_IsRecorded()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_kari);

        // Act
        await _client.SignAsync(order.Id, "Anna Hansen", Png, null);

        // Assert
        Assert.Equal("Anna Hansen", Assert.Single(Reload(order).Signatures).SignerName);
    }

    [Fact]
    public async Task GetSignatureImageAsync_Signed_ReturnsThePicture()
    {
        // Arrange
        var order = AddOrder();
        var signature = _shop.Orders.RecordSignature(order.Id, "Anna Hansen", Png, null, _kari);
        LogIn(_kari);

        // Act
        var image = await _client.GetSignatureImageAsync(order.Id, signature.Id);

        // Assert
        Assert.Equal(Png, image);
    }

    [Fact]
    public async Task SendInvoiceAsync_PartOfThePrice_IsSent()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_kari);

        // Act
        await _client.SendInvoiceAsync(order.Id, "Deposit", 300m, Today.AddDays(14));

        // Assert
        Assert.Equal(300m, Assert.Single(Reload(order).Invoices).Amount);
    }

    [Fact]
    public async Task RegisterInvoicePaymentAsync_SentInvoice_IsPaid()
    {
        // Arrange
        var order = AddOrder();
        _shop.Orders.SendInvoice(order.Id, "Deposit", 300m, Today.AddDays(14), DemoShop.AccountNumber, _kari);
        var invoice = Reload(order).Invoices.Single();
        LogIn(_kari);

        // Act
        await _client.RegisterInvoicePaymentAsync(order.Id, invoice.Id, "TX-2001");

        // Assert
        Assert.Equal(InvoiceStatus.Paid, Reload(order).Invoices.Single().Status);
    }

    [Fact]
    public async Task CancelOrderAsync_Reason_IsCancelled()
    {
        // Arrange
        var order = AddOrder();
        LogIn(_kari);

        // Act
        await _client.CancelOrderAsync(order.Id, "The customer changed their mind.");

        // Assert
        Assert.Equal(OrderStatus.Cancelled, Reload(order).Status);
    }

    [Fact]
    public async Task ChangeDueDateAsync_NewDate_IsSet()
    {
        // Arrange
        var order = AddOrder();
        var dueDate = Today.AddDays(7);
        LogIn(_kari);

        // Act
        await _client.ChangeDueDateAsync(order.Id, dueDate);

        // Assert
        Assert.Equal(dueDate, Reload(order).DueDate);
    }

    [Fact]
    public async Task ChangeStatusAsync_WaitingForCustomer_IsSet()
    {
        // Arrange
        var order = AddStartedOrder();
        LogIn(_ola);

        // Act
        await _client.ChangeStatusAsync(order.Id, "WaitingForCustomer");

        // Assert
        Assert.Equal(OrderStatus.WaitingForCustomer, Reload(order).Status);
    }

    [Fact]
    public async Task StartTimerAsync_InProgress_StartsATimer()
    {
        // Arrange
        var order = AddStartedOrder();
        LogIn(_ola);

        // Act
        await _client.StartTimerAsync(order.Id, ProductCatalog.TailoringByTheHour.Id);

        // Assert
        Assert.True(Assert.Single(Reload(order).Timers).IsRunning);
    }

    [Fact]
    public async Task StopTimerAsync_RunningTimer_StopsIt()
    {
        // Arrange
        var order = AddStartedOrder();
        var timerId = _shop.Orders.StartTimer(order.Id, ProductCatalog.TailoringByTheHour.Id, _ola).Timers.Single().Id;
        LogIn(_ola);

        // Act
        await _client.StopTimerAsync(order.Id, timerId);

        // Assert
        Assert.False(Reload(order).Timers.Single().IsRunning);
    }
}
