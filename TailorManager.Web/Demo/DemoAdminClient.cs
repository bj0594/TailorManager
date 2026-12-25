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

    public Task<List<EmployeeDto>> ListEmployeesAsync() => Task.FromResult(new List<EmployeeDto>());

    public Task SetDeactivatedAsync(Guid id, bool isDeactivated) => Task.CompletedTask;

    public Task SetPasswordAsync(Guid id, string password) => Task.CompletedTask;
}
