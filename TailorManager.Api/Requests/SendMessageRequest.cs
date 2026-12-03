using TailorManager.Core;

namespace TailorManager.Api;

// POST /orders/{orderId}/messages (milestone 2)
public record SendMessageRequest(CommunicationChannel Channel, string Content);
