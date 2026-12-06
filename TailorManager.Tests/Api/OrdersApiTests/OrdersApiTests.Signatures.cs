using System.Net;
using System.Net.Http.Json;

namespace TailorManager.Tests;

// POST /orders/{orderId}/signatures and GET …/signatures/{signatureId} (api.md, milestone 3). The base class is in OrdersApiTests.cs.
public partial class OrdersApiTests
{
    [Fact]
    public async Task PostOrdersSignatures_FrontDesk_ReturnsCreatedWithoutThePicture()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await frontDesk.SignAsync(order.Id);

        // Assert: the signature and the text, but not the picture, which has its own address
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains(Examples.CustomerName, json);
        Assert.Contains("signedText", json);
        Assert.DoesNotContain("image", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PostOrdersSignatures_Workshop_ReturnsForbidden()
    {
        // Arrange
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();

        // Act
        var response = await workshop.SignAsync(order.Id);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetOrdersSignature_Signed_ReturnsThePng()
    {
        // Arrange: Anna signs at the counter, and Ola opens the signature in the workshop
        var frontDesk = await _factory.LogInAsFrontDeskAsync();
        var workshop = await _factory.LogInAsWorkshopAsync();
        var order = await frontDesk.CreateOrderAsync();
        var signature = await (await frontDesk.SignAsync(order.Id)).Content.ReadFromJsonAsync<SignatureResponse>();

        // Act
        var response = await workshop.GetAsync($"/orders/{order.Id}/signatures/{signature!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Convert.FromBase64String(Examples.SignaturePng), await response.Content.ReadAsByteArrayAsync());
    }
}
