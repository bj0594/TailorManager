namespace TailorManager.Core;

// The customer's written agreements at intake (§2): to the order, and to a possible inspection fee.
// They come from the signed paper form here, or from the signature on the tablet (OrderService.Signatures.cs).
// Approved changes are in OrderService.Decisions.cs.
public partial class OrderService
{
    // The customer's agreement to the order and the price, usually the signed intake form.
    public CustomerApproval RecordInitialApproval(Guid id, ApprovalMethod method, string? documentReference, User employee)
    {
        var order = GetOrder(id);

        // A signed form is found again by its reference, like FORM-1001.
        if (method == ApprovalMethod.SignedForm)
        {
            RequireText(documentReference, "The signed form needs a document reference.");
        }

        var approval = AddInitialApproval(order, method, documentReference, employee);
        Save(order);
        return approval;
    }

    // The agreement to a possible inspection fee. It does not change the price: charging the fee is Later (§6).
    public CustomerApproval RecordInspectionFeeAgreement(Guid id, decimal amount, string documentReference, User employee)
    {
        var order = GetOrder(id);
        RequireNotNegative(amount, "The inspection fee cannot be negative.");
        RequireText(documentReference, "The signed form needs a document reference.");

        var approval = AddInspectionFeeAgreement(order, amount, documentReference, employee);
        Save(order);
        return approval;
    }

    // The approval of the order as it is now, with its history line. The caller saves the order.
    private CustomerApproval AddInitialApproval(Order order, ApprovalMethod method, string? documentReference, User employee)
    {
        var approval = new CustomerApproval
        {
            Id = Guid.NewGuid(),
            Scope = ApprovalScope.InitialOrder,
            Method = method,
            ApprovedAt = _clock.GetUtcNow(),
            DocumentReference = documentReference,
            ApprovedAmount = order.CurrentAgreedPrice,
            ApprovedTerms = order.WorkDescription
        };
        order.CustomerApprovals.Add(approval);
        AddHistory(order, employee, ActivityType.InitialApprovalRecorded, relatedEntityId: approval.Id);
        return approval;
    }

    // The agreement to the inspection fee, always on a signed form, with its history line. The caller saves the order.
    private CustomerApproval AddInspectionFeeAgreement(Order order, decimal amount, string documentReference, User employee)
    {
        var approval = new CustomerApproval
        {
            Id = Guid.NewGuid(),
            Scope = ApprovalScope.InspectionFee,
            Method = ApprovalMethod.SignedForm,
            ApprovedAt = _clock.GetUtcNow(),
            DocumentReference = documentReference,
            ApprovedAmount = amount
        };
        order.CustomerApprovals.Add(approval);
        AddHistory(order, employee, ActivityType.InspectionFeeAgreementRecorded, relatedEntityId: approval.Id);
        return approval;
    }
}
