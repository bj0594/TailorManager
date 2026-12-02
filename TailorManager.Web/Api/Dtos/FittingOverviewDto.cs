namespace TailorManager.Web.Api;

// One fitting on the FrontDesk start page, as GET /fittings sends it (api.md).
public record FittingOverviewDto(Guid OrderId, int OrderNumber, string CustomerName, Guid FittingId, DateTimeOffset ScheduledAt, DateTimeOffset? CompletedAt);
