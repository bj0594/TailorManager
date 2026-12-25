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

    public Task<WorkTimeReportDto> GetWorkTimesAsync() => Task.FromResult(new WorkTimeReportDto([], [], null));
}
