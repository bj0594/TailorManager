using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Answers what the test asks for: Succeeds = true or false, and Error is the message a failed registration gives.
// LastUsername and LastPassword are the last login. RegistrationOpen is the answer to IsRegistrationOpenAsync.
public class FakeAuthClient : IAuthClient
{
    public bool Succeeds { get; set; }
    public string Error { get; set; } = "That email is already registered.";
    public string? LastUsername { get; private set; }
    public string? LastPassword { get; private set; }

    public Task<bool> LoginAsync(string username, string password)
    {
        LastUsername = username;
        LastPassword = password;
        return Task.FromResult(Succeeds);
    }

    public Task<string?> RegisterAsync(string username, string password, string firstName, string lastName, string role) => Task.FromResult<string?>(Succeeds ? null : Error);

    public bool RegistrationOpen { get; set; } = true;

    public Task<bool> IsRegistrationOpenAsync() => Task.FromResult(RegistrationOpen);
}
