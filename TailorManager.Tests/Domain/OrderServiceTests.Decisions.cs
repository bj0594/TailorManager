using TailorManager.Core;

namespace TailorManager.Tests;

// The customer's decisions on a change (OrderService.Decisions.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void RequestCustomerDecision_OrderInProgress_SetsWaitingForCustomer()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act
        var changed = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee);

        // Assert
        Assert.Equal(OrderStatus.WaitingForCustomer, changed.Status);
        var request = Assert.Single(changed.CustomerDecisionRequests);
        Assert.Equal(Examples.ProposedWorkChange, request.ProposedWorkChange);
        Assert.Equal(Examples.ProposedPriceAdjustment, request.ProposedPriceAdjustment);
        Assert.Equal(DecisionStatus.Pending, request.Status);
        Assert.Contains(changed.History, h => h.Type == ActivityType.CustomerDecisionRequested && h.RelatedEntityId == request.Id);
        Assert.Contains(changed.History, h => h.Type == ActivityType.NotificationRequested);
        Assert.Equal(Examples.AgreedPrice, changed.OutstandingBalance);
    }

    [Fact]
    public void RequestCustomerDecision_AlreadyWaiting_AddsTheRequestWithoutANewNotification()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee);

        // Act
        var changed = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, null, null, _app.Employee);

        // Assert
        Assert.Equal(OrderStatus.WaitingForCustomer, changed.Status);
        Assert.Equal(2, changed.CustomerDecisionRequests.Count);
        Assert.Single(changed.History, h => h.Type == ActivityType.NotificationRequested);
    }

    [Fact]
    public void RecordCustomerDecision_Approved_UpdatesTheAgreedPrice()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var request = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee)
            .CustomerDecisionRequests.Single();
        var communicationId = _app.AddCustomerResponse(order.Id);

        // Act
        var changed = _service.RecordCustomerDecision(order.Id, request.Id, communicationId, true, _app.Employee);

        // Assert
        Assert.Equal(DecisionStatus.Approved, request.Status);
        Assert.Equal(communicationId, request.ResponseCommunicationId);
        var approval = Assert.Single(changed.CustomerApprovals);
        Assert.Equal(ApprovalScope.WorkChange, approval.Scope);
        Assert.Equal(request.Id, approval.RelatedDecisionRequestId);
        Assert.Equal(Examples.ProposedWorkChange, approval.ApprovedTerms);
        Assert.Equal(approval.Id, Assert.Single(changed.ApprovedPriceAdjustments).CustomerApprovalId);
        Assert.Equal(Examples.AgreedPrice + Examples.ProposedPriceAdjustment, changed.CurrentAgreedPrice);
        Assert.Equal(Examples.AgreedPrice + Examples.ProposedPriceAdjustment, changed.OutstandingBalance);
        Assert.Equal(OrderStatus.InProgress, changed.Status);
    }

    [Fact]
    public void RecordCustomerDecision_ApprovedWithoutPrice_KeepsTheAgreedPrice()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var request = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, null, null, _app.Employee)
            .CustomerDecisionRequests.Single();

        // Act
        var changed = _service.RecordCustomerDecision(order.Id, request.Id, _app.AddCustomerResponse(order.Id), true, _app.Employee);

        // Assert
        Assert.Equal(DecisionStatus.Approved, request.Status);
        Assert.Single(changed.CustomerApprovals);
        Assert.Empty(changed.ApprovedPriceAdjustments);
        Assert.Equal(Examples.AgreedPrice, changed.CurrentAgreedPrice);
    }

    [Fact]
    public void RecordCustomerDecision_Rejected_KeepsTheAgreedWorkAndPrice()
    {
        // Arrange
        var order = _app.AddOrderInProgress();
        var request = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee)
            .CustomerDecisionRequests.Single();

        // Act
        var changed = _service.RecordCustomerDecision(order.Id, request.Id, _app.AddCustomerResponse(order.Id), false, _app.Employee);

        // Assert
        Assert.Equal(DecisionStatus.Rejected, request.Status);
        Assert.Empty(changed.CustomerApprovals);
        Assert.Empty(changed.ApprovedPriceAdjustments);
        Assert.Equal(Examples.AgreedPrice, changed.CurrentAgreedPrice);
        Assert.Equal(Examples.WorkDescription, changed.WorkDescription);
    }

    [Fact]
    public void RecordCustomerDecision_AnotherRequestPending_KeepsWaitingForCustomer()
    {
        // Arrange: two requests, and the customer answers the first
        var order = _app.AddOrderInProgress();
        _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee);
        var requests = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, null, null, _app.Employee).CustomerDecisionRequests;

        // Act
        var afterFirst = _service.RecordCustomerDecision(order.Id, requests[0].Id, _app.AddCustomerResponse(order.Id), true, _app.Employee).Status;
        var afterSecond = _service.RecordCustomerDecision(order.Id, requests[1].Id, _app.AddCustomerResponse(order.Id), false, _app.Employee).Status;

        // Assert
        Assert.Equal(OrderStatus.WaitingForCustomer, afterFirst);
        Assert.Equal(OrderStatus.InProgress, afterSecond);
    }

    [Fact]
    public void RequestCustomerDecision_NotInProgress_ThrowsInvalidOrderStatusException()
    {
        // Arrange: a Submitted order
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<InvalidOrderStatusException>(() =>
            _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).CustomerDecisionRequests);
    }

    [Fact]
    public void RecordCustomerDecision_NoWrittenResponse_ThrowsInvalidOperationException()
    {
        // Arrange: a request, and an id that is not a message on the order
        var order = _app.AddOrderInProgress();
        var request = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee)
            .CustomerDecisionRequests.Single();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(() =>
            _service.RecordCustomerDecision(order.Id, request.Id, Guid.NewGuid(), true, _app.Employee));
        Assert.Equal("Record the customer's written response first.", error.Message);
        Assert.Equal(DecisionStatus.Pending, request.Status);
    }

    [Fact]
    public void RecordCustomerDecision_AlreadyAnswered_ThrowsAndChangesNothing()
    {
        // Arrange: a request the customer has approved
        var order = _app.AddOrderInProgress();
        var request = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee)
            .CustomerDecisionRequests.Single();
        _service.RecordCustomerDecision(order.Id, request.Id, _app.AddCustomerResponse(order.Id), true, _app.Employee);
        var secondResponse = _app.AddCustomerResponse(order.Id);

        // Act + Assert
        Assert.Throws<InvalidOperationException>(() =>
            _service.RecordCustomerDecision(order.Id, request.Id, secondResponse, false, _app.Employee));
        var found = _service.GetOrder(order.Id);
        Assert.Equal(DecisionStatus.Approved, request.Status);
        Assert.Single(found.CustomerApprovals);
        Assert.Equal(Examples.AgreedPrice + Examples.ProposedPriceAdjustment, found.CurrentAgreedPrice);
    }

    [Fact]
    public void RequestCustomerDecision_EmptyChange_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrderInProgress();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => _service.RequestCustomerDecision(order.Id, "", Examples.ProposedPriceAdjustment, null, _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).CustomerDecisionRequests);
    }

    [Fact]
    public void RecordCustomerDecision_UnknownRequest_ThrowsKeyNotFoundException()
    {
        // Arrange: an order with a written response, but no request with the id
        var order = _app.AddOrderInProgress();
        var response = _app.AddCustomerResponse(order.Id);

        // Act + Assert
        Assert.Throws<KeyNotFoundException>(() => _service.RecordCustomerDecision(order.Id, Guid.NewGuid(), response, true, _app.Employee));
    }

    [Fact]
    public void RecordCustomerDecision_ApprovedBySms_RecordsSmsAsTheMethod()
    {
        // Arrange: the customer answers by SMS
        var order = _app.AddOrderInProgress();
        var request = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee)
            .CustomerDecisionRequests.Single();
        var sms = TestData.NewCommunication(CommunicationChannel.SMS);
        _service.RecordCommunication(order.Id, sms, _app.Employee);

        // Act
        var changed = _service.RecordCustomerDecision(order.Id, request.Id, sms.Id, true, _app.Employee);

        // Assert
        Assert.Equal(ApprovalMethod.SMS, Assert.Single(changed.CustomerApprovals).Method);
    }

    [Fact]
    public void RecordCustomerDecision_AnswerInPerson_ApprovesInPerson()
    {
        // Arrange: Anna says yes at the fitting, and Ola writes down what she said
        var order = _app.AddOrderInProgress();
        var request = _service.RequestCustomerDecision(order.Id, Examples.ProposedWorkChange, Examples.ProposedPriceAdjustment, null, _app.Employee)
            .CustomerDecisionRequests.Single();
        var answer = TestData.NewCommunication(CommunicationChannel.InPerson);
        _service.RecordCommunication(order.Id, answer, _app.Employee);

        // Act
        var changed = _service.RecordCustomerDecision(order.Id, request.Id, answer.Id, true, _app.Employee);

        // Assert
        Assert.Equal(ApprovalMethod.InPerson, Assert.Single(changed.CustomerApprovals).Method);
    }
}
