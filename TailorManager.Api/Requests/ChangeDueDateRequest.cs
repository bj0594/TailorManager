namespace TailorManager.Api;

// PATCH /orders/{orderId}/due-date (milestone 3): the new due date, or null for none.
public record ChangeDueDateRequest(DateOnly? DueDate);
