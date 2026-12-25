namespace TailorManager.Web.Api;

// What the admin pages ask the API for. AdminClient calls the API, DemoAdminClient runs the live demo, and
// FakeAdminClient is used in the tests. The actions throw HttpRequestException with the API's message when it says no.
public interface IAdminClient
{
    Task<WorkTimeReportDto> GetWorkTimesAsync();
    Task<List<EmployeeDto>> ListEmployeesAsync();

    // true for an employee who left, false to let them back in.
    Task SetDeactivatedAsync(Guid id, bool isDeactivated);

    // A new password for an employee who forgot theirs.
    Task SetPasswordAsync(Guid id, string password);
}
