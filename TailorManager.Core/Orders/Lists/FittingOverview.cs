namespace TailorManager.Core;

// One fitting on the FrontDesk start page (§4): when, for which order, and for whom.
public record FittingOverview(Guid OrderId, int OrderNumber, string CustomerName, Guid FittingId, DateTimeOffset ScheduledAt, DateTimeOffset? CompletedAt);
