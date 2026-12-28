using TailorManager.Core;
using TailorManager.Web.Demo;
using Roles = TailorManager.Web.Api.Roles;

namespace TailorManager.Web.Tests;

// The live demo logs in and registers without the API. The rules are the same as in AuthService and AuthController.
public class DemoAuthClientTests : DemoTestBase
{
    private readonly DemoAuthClient _client;

    public DemoAuthClientTests()
    {
        _client = new DemoAuthClient(_shop, _tokens);
    }

    [Fact]
    public async Task RegisterAsync_LoggedIn_ReturnsNoError()
    {
        // Arrange
        LogIn(_kari);

        // Act
        var error = await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);

        // Assert
        Assert.Null(error);
    }

    [Fact]
    public async Task LoginAsync_RegisteredEmployee_SetsTokenAndRole()
    {
        // Arrange
        LogIn(_kari);
        await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);
        _tokens.Token = null;

        // Act
        var loggedIn = await _client.LoginAsync("per@tailor.no", "Secret-123");

        // Assert
        Assert.True(loggedIn);
        Assert.Equal("per@tailor.no", _tokens.Token);
        Assert.Equal(Roles.Workshop, _tokens.Role);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsFalse()
    {
        // Arrange
        LogIn(_kari);
        await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);
        _tokens.Token = null;

        // Act
        var loggedIn = await _client.LoginAsync("per@tailor.no", "wrong");

        // Assert
        Assert.False(loggedIn);
        Assert.Null(_tokens.Token);
    }

    [Fact]
    public async Task RegisterAsync_NewEmployee_StoresOnlyTheHash()
    {
        // Arrange
        LogIn(_kari);

        // Act
        await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);

        // Assert
        var stored = _shop.Users.GetByUsername("per@tailor.no")!.PasswordHash;
        Assert.DoesNotContain("Secret-123", stored);
    }

    [Fact]
    public async Task LoginAsync_EmailWithCapitalsAndSpaces_LogsIn()
    {
        // Arrange
        LogIn(_kari);
        await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);
        _tokens.Token = null;

        // Act
        var loggedIn = await _client.LoginAsync(" Per@Tailor.no ", "Secret-123");

        // Assert
        Assert.True(loggedIn);
    }

    [Fact]
    public async Task RegisterAsync_TakenEmail_ReturnsTheMessage()
    {
        // Arrange
        LogIn(_kari);
        await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);

        // Act
        var error = await _client.RegisterAsync(" Per@Tailor.no", "Other-456", "Per", "Olsen", Roles.FrontDesk);

        // Assert
        Assert.Equal("That email is already registered.", error);
    }

    [Fact]
    public async Task RegisterAsync_NotLoggedIn_ReturnsTheMessage()
    {
        // Act
        var error = await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);

        // Assert
        Assert.Equal("Log in to register an employee.", error);
    }

    [Fact]
    public async Task LoginAsync_Admin_IsAdmin()
    {
        // Arrange: Anne, the owner
        _shop.Users.Add(new User { Id = Guid.NewGuid(), Username = "anne@tailor.no", PasswordHash = DemoAuthClient.Hash("Secret-123"), FirstName = "Anne", LastName = "Berg", Role = Roles.Admin });

        // Act
        await _client.LoginAsync("anne@tailor.no", "Secret-123");

        // Assert
        Assert.True(_tokens.IsAdmin);
        Assert.Equal(Roles.Admin, _tokens.Role);
    }

    [Fact]
    public async Task LoginAsync_Deactivated_ReturnsFalse()
    {
        // Arrange: Per has left the shop
        LogIn(_kari);
        await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);
        _shop.Users.GetByUsername("per@tailor.no")!.IsDeactivated = true;
        _tokens.Token = null;

        // Act
        var loggedIn = await _client.LoginAsync("per@tailor.no", "Secret-123");

        // Assert
        Assert.False(loggedIn);
    }

    [Fact]
    public async Task RegisterAsync_EmployeeWhenThereIsAnAdmin_ReturnsTheMessage()
    {
        // Arrange: the shop has an admin, and Kari is logged in
        _shop.Users.Add(new User { Id = Guid.NewGuid(), Username = "anne@tailor.no", FirstName = "Anne", LastName = "Berg", Role = Roles.Admin });
        LogIn(_kari);

        // Act
        var error = await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);

        // Assert
        Assert.Equal("Only the admin can register employees.", error);
    }

    [Fact]
    public async Task IsRegistrationOpenAsync_ShopWithEmployees_ReturnsFalse()
    {
        // Act: Kari and Ola are there already (DemoTestBase)
        var open = await _client.IsRegistrationOpenAsync();

        // Assert
        Assert.False(open);
    }

    [Fact]
    public async Task LoginAsync_RegisteredEmployee_StoresTheUsername()
    {
        // Arrange
        LogIn(_kari);
        await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);
        _tokens.Token = null;

        // Act
        await _client.LoginAsync("Per@Tailor.no", "Secret-123");

        // Assert
        Assert.Equal("per@tailor.no", _tokens.Username);
    }

    [Fact]
    public async Task LoginAsync_RegisteredEmployee_StoresTheUserId()
    {
        // Arrange
        LogIn(_kari);
        await _client.RegisterAsync("per@tailor.no", "Secret-123", "Per", "Berg", Roles.Workshop);
        _tokens.Token = null;

        // Act
        await _client.LoginAsync("per@tailor.no", "Secret-123");

        // Assert
        Assert.Equal(_shop.Users.GetByUsername("per@tailor.no")!.Id, _tokens.UserId);
    }

    [Fact]
    public async Task RegisterAsync_ShortPassword_SaysHowLong()
    {
        // Arrange
        LogIn(_kari);

        // Act
        var error = await _client.RegisterAsync("per@tailor.no", "Kort-12", "Per", "Berg", Roles.Workshop);

        // Assert
        Assert.Equal("The password must be at least 8 characters.", error);
        Assert.Null(_shop.Users.GetByUsername("per@tailor.no"));
    }
}
