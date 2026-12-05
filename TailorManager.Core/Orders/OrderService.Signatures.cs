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

        var approval = new CustomerApproval
        {
            Id = Guid.NewGuid(),
            Scope = ApprovalScope.InitialOrder,
            Method = ApprovalMethod.SignedForm,
            ApprovedAt = signature.SignedAt,
            DocumentReference = signature.Id.ToString(),
            ApprovedAmount = order.CurrentAgreedPrice,
            ApprovedTerms = order.WorkDescription
        };
        order.CustomerApprovals.Add(approval);
        AddHistory(order, employee, ActivityType.InitialApprovalRecorded, relatedEntityId: approval.Id);

        if (inspectionFee is > 0)
        {
            var fee = new CustomerApproval
            {
                Id = Guid.NewGuid(),
                Scope = ApprovalScope.InspectionFee,
                Method = ApprovalMethod.SignedForm,
                ApprovedAt = signature.SignedAt,
                DocumentReference = signature.Id.ToString(),
                ApprovedAmount = inspectionFee
            };
            order.CustomerApprovals.Add(fee);
            AddHistory(order, employee, ActivityType.InspectionFeeAgreementRecorded, relatedEntityId: fee.Id);
        }
        Save(order);
        return signature;
    }
}
