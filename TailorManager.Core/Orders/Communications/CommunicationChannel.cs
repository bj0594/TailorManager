namespace TailorManager.Core;

// How a message was sent (§4).
public enum CommunicationChannel
{
    Email,
    SMS,

    // Milestone 3: what the customer said at the counter or a fitting, recorded by the employee. Never sent.
    InPerson
}
