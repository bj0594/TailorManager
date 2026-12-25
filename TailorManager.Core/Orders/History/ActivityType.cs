namespace TailorManager.Core;

// What a line in the history is about (§4, History). StatusChanged is written by every status change.
public enum ActivityType
{
    OrderCreated,
    InitialApprovalRecorded,
    StatusChanged,
    WorkNoteAdded,
    CustomerDecisionRequested,
    CustomerDecisionRecorded,
    FittingScheduled,
    FittingCompleted,
    CommunicationRecorded,
    PriceAdjusted,
    InspectionFeeAgreementRecorded,
    NotificationRequested,
    PaymentReceived,
    OrderAssigned,
    LineAdded,
    CommunicationFailed,
    MeasurementRecorded,
    InvoiceSent,
    CustomerAnonymized,
    DueDateChanged,
    TimerStarted,
    TimerStopped
}
