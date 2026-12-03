namespace TailorManager.Core;

// What happened to the message. Failed keeps the status of the order (§5, Failed communication).
// Queued: waiting to be sent (milestone 2). Delivered: the provider says it arrived.
// The new values come last, so the numbers stored in the database stay the same.
public enum CommunicationOutcome
{
    Sent,
    Received,
    Failed,
    Queued,
    Delivered
}
