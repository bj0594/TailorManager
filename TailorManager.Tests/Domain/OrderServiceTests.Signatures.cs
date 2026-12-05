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

    [Fact]
    public void RecordSignature_WithInspectionFee_IsTheFeeAgreementToo()
    {
        // Arrange
        var order = _app.AddOrder();

        // Act
        var signature = _service.RecordSignature(order.Id, Examples.CustomerName, Examples.SignaturePng, Examples.InspectionFeeAmount, _app.Employee);

        // Assert: the fee is in the signed text, and the agreement points to the same signature
        Assert.Contains("Undersøkelsesgebyr: 150 kr", signature.SignedText);
        var fee = Assert.Single(_service.GetOrder(order.Id).CustomerApprovals, a => a.Scope == ApprovalScope.InspectionFee);
        Assert.Equal(Examples.InspectionFeeAmount, fee.ApprovedAmount);
        Assert.Equal(signature.Id.ToString(), fee.DocumentReference);
    }

    [Theory]
    [InlineData("", Examples.SignaturePng)]
    [InlineData(Examples.CustomerName, "")]
    [InlineData(Examples.CustomerName, "not base64!")]
    [InlineData(Examples.CustomerName, "aGVsbG8=")]
    public void RecordSignature_InvalidInput_ThrowsAndChangesNothing(string signerName, string imagePngBase64)
    {
        // Arrange: the last two are not a picture, and "hello" in base64 is not a PNG
        var order = _app.AddOrder();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => _service.RecordSignature(order.Id, signerName, imagePngBase64, null, _app.Employee));
        var found = _service.GetOrder(order.Id);
        Assert.Empty(found.Signatures);
        Assert.Empty(found.CustomerApprovals);
    }
}
