namespace TailorManager.Core;

// No notification with the id for the logged-in employee (§4). Another employee's notification is not found either,
// so nobody learns that it exists. It is a KeyNotFoundException, so the API answers 404.
public class NotificationNotFoundException(Guid id) : KeyNotFoundException($"Notification {id} was not found.");
