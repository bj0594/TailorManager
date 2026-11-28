using TailorManager.Core;

namespace TailorManager.Tests;

// The written agreements at intake (OrderService.Approvals.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void RecordInitialApproval_SignedForm_RecordsTheApproval()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act
        var approval = _service.RecordInitialApproval(order.Id, ApprovalMethod.SignedForm, Examples.ApprovalDocumentReference, _app.Employee);

        // Assert
        Assert.Equal(ApprovalScope.InitialOrder, approval.Scope);
        Assert.Equal(ApprovalMethod.SignedForm, approval.Method);
        Assert.Equal(Examples.ApprovalDocumentReference, approval.DocumentReference);
        Assert.Equal(Examples.AgreedPrice, approval.ApprovedAmount);
        var found = _service.GetOrder(order.Id);
        Assert.Contains(approval, found.CustomerApprovals);
        Assert.Contains(found.History, h => h.Type == ActivityType.InitialApprovalRecorded && h.RelatedEntityId == approval.Id);
    }

    [Fact]
    public void RecordInspectionFeeAgreement_SignedForm_RecordsTheAmountAndReference()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act
        var approval = _service.RecordInspectionFeeAgreement(order.Id, Examples.InspectionFeeAmount, Examples.InspectionFeeDocumentReference, _app.Employee);

        // Assert
        Assert.Equal(ApprovalScope.InspectionFee, approval.Scope);
        Assert.Equal(Examples.InspectionFeeAmount, approval.ApprovedAmount);
        Assert.Equal(Examples.InspectionFeeDocumentReference, approval.DocumentReference);
        var found = _service.GetOrder(order.Id);
        Assert.Contains(approval, found.CustomerApprovals);
        Assert.Contains(found.History, h => h.Type == ActivityType.InspectionFeeAgreementRecorded && h.RelatedEntityId == approval.Id);
        Assert.Equal(Examples.AgreedPrice, found.CurrentAgreedPrice);
    }

    [Fact]
    public void RecordInitialApproval_SignedFormWithoutReference_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => _service.RecordInitialApproval(order.Id, ApprovalMethod.SignedForm, null, _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).CustomerApprovals);
    }

    [Fact]
    public void RecordInspectionFeeAgreement_NegativeAmount_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<ArgumentException>(() =>
            _service.RecordInspectionFeeAgreement(order.Id, -1m, Examples.InspectionFeeDocumentReference, _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).CustomerApprovals);
    }

    [Fact]
    public void RecordInspectionFeeAgreement_WithoutReference_ThrowsArgumentException()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<ArgumentException>(() =>
            _service.RecordInspectionFeeAgreement(order.Id, Examples.InspectionFeeAmount, "", _app.Employee));
        Assert.Empty(_service.GetOrder(order.Id).CustomerApprovals);
    }
}
