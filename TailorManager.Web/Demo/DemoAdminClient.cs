using TailorManager.Core;
using TailorManager.Web.Api;

namespace TailorManager.Web.Demo;

// The admin pages without the API, for the live demo. The rules are the same as in EmployeeService in the API:
// the list is sorted by name and has no passwords, nobody deactivates themselves, and a new password is stored as a hash.
public class DemoAdminClient : IAdminClient
{
    private readonly DemoShop _shop;
    private readonly TokenStore _tokens;

    public DemoAdminClient(DemoShop shop, TokenStore tokens)
    {
        _shop = shop;
        _tokens = tokens;
    }

    public Task<WorkTimeReportDto> GetWorkTimesAsync() =>
        DemoApi.Answer<WorkTimeReportDto>(() => _shop.Orders.GetWorkTimes());

    public Task<List<EmployeeDto>> ListEmployeesAsync() =>
        DemoApi.Answer<List<EmployeeDto>>(() => _shop.Users.GetAll()
            .OrderBy(u => u.FirstName, StringComparer.Ordinal).ThenBy(u => u.LastName, StringComparer.Ordinal)
            .Select(u => new EmployeeDto(u.Id, u.Username, u.FirstName, u.LastName, u.Role, u.IsDeactivated))
            .ToList());

    public Task SetDeactivatedAsync(Guid id, bool isDeactivated) =>
        DemoApi.Run(() =>
        {
            if (isDeactivated && id == _shop.Employee(_tokens).Id)
            {
                throw new InvalidOperationException("You cannot deactivate yourself.");
            }
            Employee(id).IsDeactivated = isDeactivated;
        });

    public Task SetPasswordAsync(Guid id, string password) =>
        DemoApi.Run(() =>
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException("The password is required.");
            }
            Employee(id).PasswordHash = DemoAuthClient.Hash(password);
        });

    private User Employee(Guid id) =>
        _shop.Users.GetById(id) ?? throw new KeyNotFoundException("The employee was not found.");
}
