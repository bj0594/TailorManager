namespace TailorManager.Core;

// No order with the id (§4). It is a KeyNotFoundException, so the API answers 404.
public class OrderNotFoundException(Guid id) : KeyNotFoundException($"Order {id} was not found.");
