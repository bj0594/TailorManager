namespace TailorManager.Core;

// What happened to the message. Failed keeps the status of the order (§5, Failed communication).
public enum CommunicationOutcome
{
    Sent,
    Received,
    Failed
}
