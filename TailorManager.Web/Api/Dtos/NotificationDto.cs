namespace TailorManager.Web.Api;

// One notification, as GET /notifications sends it (api.md). Type is CustomerReplied or OrderTakenOver.
public record NotificationDto(Guid Id, Guid OrderId, int OrderNumber, string Type, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
