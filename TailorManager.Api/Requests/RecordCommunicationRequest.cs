using TailorManager.Core;

namespace TailorManager.Api;

// POST /orders/{orderId}/communications
public record RecordCommunicationRequest(
    CommunicationChannel Channel,
    CommunicationDirection Direction,
    CommunicationSource Source,
    string Content,
    CommunicationOutcome Outcome,
    DateTimeOffset OccurredAt)
{
    // The entry Core records. Core gives it the id.
    public CommunicationEntry ToEntry() => new()
    {
        Channel = Channel,
        Direction = Direction,
        Source = Source,
        Content = Content,
        Outcome = Outcome,
        OccurredAt = OccurredAt
    };
}
