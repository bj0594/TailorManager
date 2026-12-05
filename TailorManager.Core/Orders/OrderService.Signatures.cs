namespace TailorManager.Core;

// The customer signs the order confirmation on the tablet, as the last step when the order is created (milestone 3).
// The signature becomes the initial approval, like the signed paper form (OrderService.Approvals.cs): the approval's
// document reference is the signature's id, so the website can show the signature from the approval.
public partial class OrderService
{
    public OrderSignature RecordSignature(Guid id, string signerName, string imagePngBase64, decimal? inspectionFee, User employee)
    {
        var order = GetOrder(id);
        var signature = new OrderSignature
        {
            Id = Guid.NewGuid(),
            SignerName = signerName.Trim(),
            SignedAt = _clock.GetUtcNow(),
            SignedText = MessageTexts.OrderConfirmation(CustomerOf(order), order, inspectionFee),
            Image = Convert.FromBase64String(imagePngBase64)
        };
        order.Signatures.Add(signature);

        // The signature is the signed form: for the order, and for the inspection fee when there is one.
        AddInitialApproval(order, ApprovalMethod.SignedForm, signature.Id.ToString(), employee);
        if (inspectionFee is { } fee and > 0)
        {
            AddInspectionFeeAgreement(order, fee, signature.Id.ToString(), employee);
        }
        Save(order);
        return signature;
    }
}
