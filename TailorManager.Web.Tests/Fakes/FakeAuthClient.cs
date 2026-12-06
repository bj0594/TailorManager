using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Answers what the test asks for: Succeeds = true or false, and Error is the message a failed registration gives.
public class FakeAuthClient : IAuthClient
{
    public bool Succeeds { get; set; }
    public string Error { get; set; } = "That email is already registered.";

    public Task<bool> LoginAsync(string username, string password) => Task.FromResult(Succeeds);
    public Task<string?> RegisterAsync(string username, string password, string firstName, string lastName, string role) => Task.FromResult<string?>(Succeeds ? null : Error);
}
