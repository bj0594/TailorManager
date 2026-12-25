using TailorManager.Web.Api;

namespace TailorManager.Web.Tests;

// Answers like GET /products: the products for the order type, or every product. The tests fill Items.
public class FakeProductsClient : IProductsClient
{
    public List<ProductDto> Items { get; } = [];

    public Task<List<ProductDto>> ListProductsAsync(string? orderType = null) =>
        Task.FromResult(Items.Where(p => orderType is null || p.OrderTypes.Contains(orderType)).ToList());

    public Task<List<ProductDto>> ListHourlyAsync() => Task.FromResult(Items.Where(p => p.Kind == "Hourly").ToList());
}
