using System.Net;
using System.Net.Http.Json;
using TailorManager.Core;

namespace TailorManager.Tests;

// POST /orders/{orderId}/approvals and …/inspection-fee-agreements (api.md). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersApprovals_SignedForm_ReturnsCreated()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.RecordInitialApprovalAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApprovalResponse>();
        Assert.Equal("InitialOrder", body!.Scope);
        Assert.Equal(Examples.ApprovalDocumentReference, body.DocumentReference);
    }

    [Fact]
    public async Task PostOrdersInspectionFeeAgreements_SignedForm_ReturnsCreated()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.RecordInspectionFeeAgreementAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApprovalResponse>();
        Assert.Equal("InspectionFee", body!.Scope);
        Assert.Equal(Examples.InspectionFeeAmount, body.ApprovedAmount);
    }

    [Fact]
    public async Task PostOrdersApprovals_SignedFormWithoutReference_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.RecordInitialApprovalAsync(order.Id, documentReference: null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersInspectionFeeAgreements_NegativeAmount_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.RecordInspectionFeeAgreementAsync(order.Id, amount: -1m);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostOrdersInspectionFeeAgreements_WithoutReference_ReturnsBadRequest()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.RecordInspectionFeeAgreementAsync(order.Id, documentReference: "");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
