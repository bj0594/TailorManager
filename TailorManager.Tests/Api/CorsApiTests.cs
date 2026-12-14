namespace TailorManager.Tests;

// The website runs in the browser (Blazor WebAssembly), on another address than the API.
// Before it sends the token, the browser asks the API if the website may call it (a preflight request).
public class CorsApiTests : ApiTestBase
{
    [Fact]
    public async Task Preflight_FromTheWebsite_AllowsTheOrigin()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Options, "/orders");
        request.Headers.Add("Origin", "http://localhost:5100");
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
        Assert.Equal("http://localhost:5100", Assert.Single(origins));
    }
}
