namespace TailorManager.Core;

// No product with the id (§4). It is a KeyNotFoundException, so the API answers 404.
public class ProductNotFoundException(Guid id) : KeyNotFoundException($"Product {id} was not found.");
