namespace TailorManager.Core;

// How the customer agreed: a signed form at intake, or a written answer by Email or SMS.
public enum ApprovalMethod
{
    SignedForm,
    Email,
    SMS,

    // Milestone 3: the customer answered at the counter or a fitting (an InPerson communication).
    InPerson
}
