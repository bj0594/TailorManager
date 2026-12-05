using TailorManager.Core;

namespace TailorManager.Tests;

// The signed order confirmation (OrderService.Signatures.cs). The fields are in OrderServiceTests.cs.
public partial class OrderServiceTests
{
    [Fact]
    public void RecordSignature_ValidInput_StoresTheSignatureAndTheInitialApproval()
    {
        // Arrange
        var customer = _app.AddCustomer();
        var order = _app.AddOrder(customer.Id);

        // Act: Anna signs on the tablet
        var signature = _service.RecordSignature(order.Id, Examples.CustomerName, Examples.SignaturePng, null, _app.Employee);

        // Assert: the signature with the text she signed, and the initial approval that points to it
        var found = _service.GetOrder(order.Id);
        Assert.Equal(signature.Id, Assert.Single(found.Signatures).Id);
        Assert.Equal(Examples.CustomerName, signature.SignerName);
        Assert.Equal(Convert.FromBase64String(Examples.SignaturePng), signature.Image);
        Assert.Equal(MessageTexts.OrderConfirmation(customer, found, null), signature.SignedText);
        var approval = Assert.Single(found.CustomerApprovals);
        Assert.Equal(ApprovalScope.InitialOrder, approval.Scope);
        Assert.Equal(ApprovalMethod.SignedForm, approval.Method);
        Assert.Equal(signature.Id.ToString(), approval.DocumentReference);
        Assert.Equal(Examples.AgreedPrice, approval.ApprovedAmount);
        Assert.Single(found.History, h => h.Type == ActivityType.InitialApprovalRecorded && h.RelatedEntityId == approval.Id);
    }
}
