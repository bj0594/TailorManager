namespace TailorManager.Api;

// PUT /customers/{customerId}: every detail, also the ones that do not change, like a new customer.
public record UpdateCustomerRequest(string Name, string Phone, string Email, string Address);
