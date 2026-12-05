namespace TailorManager.Core;

// A customer of the shop (§4). The name and the phone are required, the email and the address are "" when the
// customer does not give them (CustomerService.AddCustomer, milestone 3).
public class Customer
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
}
