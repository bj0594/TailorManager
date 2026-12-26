using TailorManager.Core;
using TailorManager.Web.Api;

namespace TailorManager.Web.Demo;

// The fixed list of products and services without the API, for the live demo, like ProductsController.
public class DemoProductsClient : IProductsClient
{
    private readonly DemoShop _shop;

    public DemoProductsClient(DemoShop shop)
    {
        _shop = shop;
    }

    public Task<List<ProductDto>> ListProductsAsync(string? orderType = null) =>
        DemoApi.Answer<List<ProductDto>>(() => _shop.Products.ListProducts(orderType is null ? null : Enum.Parse<OrderType>(orderType)));

    public Task<List<ProductDto>> ListHourlyAsync() =>
        DemoApi.Answer<List<ProductDto>>(() => _shop.Products.ListHourly());
}
