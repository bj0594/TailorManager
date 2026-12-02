namespace TailorManager.Web.Api;

// One row in the queues, as GET /orders/summary sends it (api.md).
public record StatusCountDto(string Status, int Payable, int Covered);
