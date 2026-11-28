namespace TailorManager.Core;

// The action is not allowed in the order's status (§3). The API answers 409.
public class InvalidOrderStatusException(string message) : InvalidOperationException(message);
