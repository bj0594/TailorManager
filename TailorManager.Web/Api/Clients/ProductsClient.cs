using System.Net.Http.Json;

namespace TailorManager.Web.Api;

// Calls GET /products over HTTP. The pages only know IProductsClient.
public class ProductsClient : IProductsClient
{
    private readonly HttpClient _http;

    public ProductsClient(HttpClient http, TokenStore tokens)
    {
        _http = http;
        _http.UseToken(tokens);
    }

    public async Task<List<ProductDto>> ListProductsAsync(string? orderType = null)
    {
        var url = orderType is null ? "products" : $"products?orderType={orderType}";
        return await _http.GetFromJsonAsync<List<ProductDto>>(url) ?? [];
    }

    public async Task<List<ProductDto>> ListHourlyAsync() =>
        await _http.GetFromJsonAsync<List<ProductDto>>("products/hourly") ?? [];
}
