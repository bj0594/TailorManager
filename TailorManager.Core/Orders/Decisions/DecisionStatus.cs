namespace TailorManager.Core;

// The customer's answer to a decision request. Pending until RecordCustomerDecision.
public enum DecisionStatus
{
    Pending,
    Approved,
    Rejected
}
