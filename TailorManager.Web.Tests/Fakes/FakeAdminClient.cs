using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Answers like the admin endpoints, without HTTP. The tests fill Report and Employees, and read what the page sent.
// Set Fail to make the next action throw, like the API answering 409.
public class FakeAdminClient : IAdminClient
{
    public WorkTimeReportDto Report { get; set; } = new([], [], null);
    public List<EmployeeDto> Employees { get; } = [];
    public Exception? Fail { get; set; }
    public List<(Guid Id, bool IsDeactivated)> Deactivations { get; } = [];
    public List<(Guid Id, string Password)> Passwords { get; } = [];

    public Task<WorkTimeReportDto> GetWorkTimesAsync() => Task.FromResult(Report);

    public Task<List<EmployeeDto>> ListEmployeesAsync() => Task.FromResult(Employees.ToList());

    // Changes the employee in the list, like the API, so the page shows it after it reads the list again.
    public Task SetDeactivatedAsync(Guid id, bool isDeactivated)
    {
        if (Fail is not null)
        {
            return Task.FromException(Fail);
        }
        Deactivations.Add((id, isDeactivated));
        var index = Employees.FindIndex(e => e.Id == id);
        Employees[index] = Employees[index] with { IsDeactivated = isDeactivated };
        return Task.CompletedTask;
    }

    public Task SetPasswordAsync(Guid id, string password)
    {
        Passwords.Add((id, password));
        return Task.CompletedTask;
    }
}
