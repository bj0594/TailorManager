namespace TailorManager.Web.Api;

// One line in the order's history, as the API sends it (OrderHistoryEntry in §4).
// RelatedEntityId points to the detailed record (the message, the fitting, the request), and a status change has FromStatus and ToStatus.
public record OrderHistoryDto(string Type, DateTimeOffset OccurredAt, string? ActorDisplayName, string? Note,
    Guid? RelatedEntityId = null, string? FromStatus = null, string? ToStatus = null);
