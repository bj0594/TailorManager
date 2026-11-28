namespace TailorManager.Core;

// A customer of the shop (§4). All four details are required (CustomerService.AddCustomer).
public class Customer
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
}
