namespace TailorManager.Web.Api;

// The product list, for the products step when an order is created. ProductsClient calls the API.
public interface IProductsClient
{
    Task<List<ProductDto>> ListProductsAsync(string? orderType = null);
}
