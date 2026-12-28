using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TailorManager.Core;
using TailorManager.Core.Repository;

namespace TailorManager.Tests;

// Register, log in and /auth/me, through the API with the fake repositories.
public class AuthApiTests : ApiTestBase
{
    [Fact]
    public async Task PostAuthRegister_NewUser_ReturnsCreated()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("employee"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_TakenUsername_ReturnsConflict()
    {
        // Arrange
        var credentials = ApiTestData.RegisterRequest();
        await _client.PostAsJsonAsync("/auth/register", credentials);

        // Act
        var response = await _client.PostAsJsonAsync("/auth/register", credentials);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_TakenEmail_SaysTheEmailIsRegistered()
    {
        // Arrange: the username is the employee's work email
        var credentials = ApiTestData.RegisterRequest();
        await _client.PostAsJsonAsync("/auth/register", credentials);

        // Act
        var response = await _client.PostAsJsonAsync("/auth/register", credentials);

        // Assert
        Assert.Equal("That email is already registered.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }

    [Fact]
    public async Task PostAuthRegister_NewUser_StoresOnlyHash()
    {
        // Act
        await _client.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest());

        // Assert
        var user = _factory.Services.GetRequiredService<IUserRepository>().GetByUsername("owner");
        Assert.NotEqual(Examples.Password, user!.PasswordHash);
        Assert.StartsWith("$2", user.PasswordHash);
    }

    [Fact]
    public async Task PostAuthLogin_ValidCredentials_ReturnsToken()
    {
        // Arrange
        var credentials = ApiTestData.RegisterRequest();
        await _client.PostAsJsonAsync("/auth/register", credentials);

        // Act
        var response = await _client.PostAsJsonAsync("/auth/login", credentials);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.False(string.IsNullOrEmpty(body!.Token));
    }

    [Fact]
    public async Task PostAuthLogin_WrongPassword_ReturnsUnauthorized()
    {
        // Arrange
        await _client.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest());

        // Act
        var response = await _client.PostAsJsonAsync("/auth/login", new { Username = "owner", Password = "Wrong-password-1" });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAuthMe_WithToken_ReturnsUsername()
    {
        // Arrange
        var client = await AuthHelper.CreateLoggedInClientAsync(_factory, "owner");

        // Act
        var response = await client.GetAsync("/auth/me");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var claims = await response.Content.ReadFromJsonAsync<List<ClaimResponse>>();
        Assert.Contains(claims!, c => c.Value == "owner");
    }

    [Fact]
    public async Task PostAuthRegister_InvalidRole_ReturnsBadRequest()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest(role: "Janitor"));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_MissingName_ReturnsBadRequest()
    {
        // Act: no firstName or lastName in the body
        var response = await _client.PostAsJsonAsync("/auth/register", new { Username = "owner", Password = Examples.Password, Role = Roles.FrontDesk });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_NewUser_StoresTheNames()
    {
        // Act
        await _client.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("kari"));

        // Assert
        var user = _factory.Services.GetRequiredService<IUserRepository>().GetByUsername("kari");
        Assert.Equal(Examples.EmployeeFirstName, user!.FirstName);
        Assert.Equal(Examples.EmployeeLastName, user.LastName);
    }

    [Fact]
    public async Task GetAuthMe_FrontDeskUser_ReturnsTheRole()
    {
        // Arrange
        var client = await AuthHelper.CreateLoggedInClientAsync(_factory, "frontdesk", Roles.FrontDesk);

        // Act
        var response = await client.GetAsync("/auth/me");

        // Assert
        var claims = await response.Content.ReadFromJsonAsync<List<ClaimResponse>>();
        Assert.Contains(claims!, c => c.Type.EndsWith("role") && c.Value == Roles.FrontDesk);
    }

    private record LoginResponse(string Token);
    private record ClaimResponse(string Type, string Value);

    [Fact]
    public async Task PostAuthRegister_ClosedWithUsers_ReturnsUnauthorized()
    {
        // Arrange: the registration as outside the tests, with one employee already there
        using var closed = _factory.WithClosedRegistration();
        closed.Services.GetRequiredService<IUserRepository>().Add(TestData.NewEmployee());

        // Act: someone without a token tries to register
        var response = await closed.CreateClient().PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("intruder", Roles.Workshop));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_ClosedFirstUser_ReturnsCreated()
    {
        // Arrange: a new shop, with no employees yet
        using var closed = _factory.WithClosedRegistration();

        // Act: the first employee registers without a token
        var response = await closed.CreateClient().PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("owner"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_ClosedLoggedIn_ReturnsCreated()
    {
        // Arrange: Kari is the first employee, and is logged in
        using var closed = _factory.WithClosedRegistration();
        var kari = await AuthHelper.CreateLoggedInClientAsync(closed, "kari", Roles.FrontDesk);

        // Act: she registers Ola
        var response = await kari.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("ola", Roles.Workshop, "Ola", "Nordmann"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthLogin_EmailInOtherCase_ReturnsOk()
    {
        // Arrange: Kari is registered with her work email, with capitals (milestone 3: the email is what she logs in with)
        await _client.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest(" Kari.Nordmann@Tailor.no"));

        // Act: she types it in small letters on the tablet
        var response = await _client.PostAsJsonAsync("/auth/login", new { username = "kari.nordmann@tailor.no", password = Examples.Password });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthLogin_TooManyTries_ReturnsTooManyRequests()
    {
        // Arrange: two tries a minute, and someone guessing passwords
        using var limited = _factory.WithLoginLimit(2);
        var client = limited.CreateClient();
        var guess = new { username = "kari", password = "Guess-1" };
        await client.PostAsJsonAsync("/auth/login", guess);
        await client.PostAsJsonAsync("/auth/login", guess);

        // Act
        var response = await client.PostAsJsonAsync("/auth/login", guess);

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_AdminRole_ReturnsCreated()
    {
        // Act: the shop's first admin
        var response = await _client.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("anne", Roles.Admin, "Anne", "Berg"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_AdminByEmployeeWhenThereIsAnAdmin_ReturnsForbidden()
    {
        // Arrange: Anne is the admin, and Kari at the front desk is logged in
        await AuthHelper.CreateLoggedInClientAsync(_factory, "anne", Roles.Admin, "Anne", "Berg");
        var kari = await _factory.LogInAsFrontDeskAsync();

        // Act: Kari tries to make herself an admin account
        var response = await kari.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("kari-admin", Roles.Admin));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_AdminByEmployeeWhenThereIsNoAdmin_ReturnsCreated()
    {
        // Arrange: a shop from before the Admin role, with Kari logged in
        var kari = await _factory.LogInAsFrontDeskAsync();

        // Act: she registers the owner as the first admin
        var response = await kari.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("anne", Roles.Admin, "Anne", "Berg"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthLogin_DeactivatedUser_ReturnsUnauthorized()
    {
        // Arrange: Kari has left the shop, and is deactivated
        var credentials = ApiTestData.RegisterRequest("kari");
        await _client.PostAsJsonAsync("/auth/register", credentials);
        _factory.Services.GetRequiredService<IUserRepository>().GetByUsername("kari")!.IsDeactivated = true;

        // Act: she tries with her old password
        var response = await _client.PostAsJsonAsync("/auth/login", credentials);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_EmployeeWhenThereIsAnAdmin_ReturnsForbidden()
    {
        // Arrange: the shop has an admin, and Kari at the front desk is logged in
        await _factory.LogInAsAdminAsync();
        var kari = await _factory.LogInAsFrontDeskAsync();

        // Act: she tries to add Per to the workshop
        var response = await kari.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("per", Roles.Workshop, "Per", "Berg"));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PostAuthRegister_AdminAddsAnEmployee_ReturnsCreated()
    {
        // Arrange
        var admin = await _factory.LogInAsAdminAsync();

        // Act
        var response = await admin.PostAsJsonAsync("/auth/register", ApiTestData.RegisterRequest("per", Roles.Workshop, "Per", "Berg"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private record RegistrationBody(bool Open);

    [Fact]
    public async Task GetAuthRegistration_ClosedWithUsers_ReturnsClosed()
    {
        // Arrange: the registration as outside the tests, with one employee already there
        using var closed = _factory.WithClosedRegistration();
        closed.Services.GetRequiredService<IUserRepository>().Add(TestData.NewEmployee());

        // Act: the start page asks, without a token
        var response = await closed.CreateClient().GetAsync("/auth/registration");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegistrationBody>();
        Assert.False(body!.Open);
    }

    [Fact]
    public async Task GetAuthRegistration_NewShop_ReturnsOpen()
    {
        // Arrange: a new shop, with no employees yet
        using var closed = _factory.WithClosedRegistration();

        // Act
        var body = await closed.CreateClient().GetFromJsonAsync<RegistrationBody>("/auth/registration");

        // Assert: the first employee can register
        Assert.True(body!.Open);
    }

    [Fact]
    public async Task GetAuthMe_WithToken_TheUsernameTypeEndsWithName()
    {
        // Arrange
        var client = await AuthHelper.CreateLoggedInClientAsync(_factory, "owner");

        // Act
        var claims = await client.GetFromJsonAsync<List<ClaimResponse>>("/auth/me");

        // Assert: the website finds the username by the type, like the role
        Assert.Contains(claims!, c => c.Value == "owner" && c.Type.EndsWith("/name"));
    }

    [Fact]
    public async Task GetAuthMe_WithToken_TheIdTypeEndsWithNameIdentifier()
    {
        // Arrange
        var client = await AuthHelper.CreateLoggedInClientAsync(_factory, "owner");

        // Act
        var claims = await client.GetFromJsonAsync<List<ClaimResponse>>("/auth/me");

        // Assert: the employee's id (sub in the token), which the website compares with the order's employee
        Assert.Contains(claims!, c => c.Type.EndsWith("/nameidentifier") && Guid.TryParse(c.Value, out _));
    }

    [Fact]
    public async Task PostAuthRegister_ShortPassword_SaysHowLong()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/auth/register", new
        {
            Username = "owner",
            Password = "Kort-12",
            FirstName = Examples.EmployeeFirstName,
            LastName = Examples.EmployeeLastName,
            Role = Roles.FrontDesk
        });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("The password must be at least 8 characters.", (await response.Content.ReadAsStringAsync()).Trim('"'));
    }
}
