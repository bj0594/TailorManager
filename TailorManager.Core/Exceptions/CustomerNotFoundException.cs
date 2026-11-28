namespace TailorManager.Core;

// No customer with the id (§4). It is a KeyNotFoundException, so the API answers 404.
public class CustomerNotFoundException(Guid id) : KeyNotFoundException($"Customer {id} was not found.");
