using System.Net.Http.Json;

namespace TailorManager.Web.Api;

// Calls the admin endpoints over HTTP (api.md). Only the admin gets an answer; the others get 403.
public class AdminClient : IAdminClient
{
    private readonly HttpClient _http;
    private readonly TokenStore _tokens;

    public AdminClient(HttpClient http, TokenStore tokens)
    {
        _http = http;
        _tokens = tokens;
    }

    // The token is read for each request, like OrdersClient.
    private HttpClient Http
    {
        get
        {
            _http.UseToken(_tokens);
            return _http;
        }
    }

    public async Task<WorkTimeReportDto> GetWorkTimesAsync() =>
        (await Http.GetFromJsonAsync<WorkTimeReportDto>("admin/work-times"))!;

    public async Task<List<EmployeeDto>> ListEmployeesAsync() =>
        await Http.GetFromJsonAsync<List<EmployeeDto>>("admin/employees") ?? [];

    public Task SetDeactivatedAsync(Guid id, bool isDeactivated) =>
        Http.PatchAsJsonAsync($"admin/employees/{id}/deactivated", new { isDeactivated }).EnsureSuccessAsync();

    public Task SetPasswordAsync(Guid id, string password) =>
        Http.PutAsJsonAsync($"admin/employees/{id}/password", new { password }).EnsureSuccessAsync();
}
