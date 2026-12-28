using System.Net.Http.Json;

namespace TailorManager.Web.Api;

// Logs in and registers through the API, and keeps the token and the role in TokenStore.
public class AuthClient : IAuthClient
{
    private readonly HttpClient _http;
    private readonly TokenStore _tokens;

    public AuthClient(HttpClient http, TokenStore tokens)
    {
        _http = http;
        _tokens = tokens;
    }

    public async Task<bool> LoginAsync(string username, string password)
    {
        var response = await _http.PostAsJsonAsync("auth/login", new { username, password });
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        _tokens.Token = body!.Token;

        // Asks the API who is logged in, and keeps the role, the username and the id.
        _http.UseToken(_tokens);
        var claims = await _http.GetFromJsonAsync<List<ClaimResponse>>("auth/me");
        _tokens.Role = claims?.FirstOrDefault(c => c.Type == "role" || c.Type.EndsWith("/role"))?.Value;
        _tokens.IsAdmin = _tokens.Role == Roles.Admin;
        _tokens.Username = claims?.FirstOrDefault(c => c.Type == "unique_name" || c.Type.EndsWith("/name"))?.Value;
        var id = claims?.FirstOrDefault(c => c.Type == "sub" || c.Type.EndsWith("/nameidentifier"))?.Value;
        _tokens.UserId = Guid.TryParse(id, out var userId) ? userId : null;
        return true;
    }

    // A logged-in employee registers the new one, so the token goes with it (§6, milestone 3).
    // Without a token, only the very first employee can register.
    public async Task<string?> RegisterAsync(string username, string password, string firstName, string lastName, string role)
    {
        _http.UseToken(_tokens);
        var response = await _http.PostAsJsonAsync("auth/register", new { username, password, firstName, lastName, role });
        if (response.IsSuccessStatusCode)
        {
            return null;
        }

        // 409 and the role check answer with the message as text. A missing field answers with a validation object ({ … }) instead.
        var text = await response.Content.ReadAsStringAsync();
        return text.StartsWith('{') ? "Fill in every field." : text.Trim('"');
    }

    // Asks without a token, so the start page knows whether to show Register.
    public async Task<bool> IsRegistrationOpenAsync()
    {
        var body = await _http.GetFromJsonAsync<RegistrationResponse>("auth/registration");
        return body!.Open;
    }

    private record LoginResponse(string Token);
    private record RegistrationResponse(bool Open);
    private record ClaimResponse(string Type, string Value);
}
