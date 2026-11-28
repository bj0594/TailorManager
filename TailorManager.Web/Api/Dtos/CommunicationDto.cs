namespace TailorManager.Web.Api;

// An email or SMS to or from the customer, as the API sends it (CommunicationEntry in §4).
public record CommunicationDto(Guid Id, string Channel, string Direction, string Source, string Content, string Outcome, DateTimeOffset OccurredAt);
