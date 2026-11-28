namespace TailorManager.Web.Api;

// What the page sends to record an email or SMS: the body of POST /orders/{orderId}/communications in api.md.
public record CommunicationInput(string Channel, string Direction, string Source, string Content, string Outcome, DateTimeOffset OccurredAt);
