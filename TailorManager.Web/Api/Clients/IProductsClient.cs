namespace TailorManager.Web.Api;

// The product list, for the products step when an order is created, and for the timer. ProductsClient calls the API.
public interface IProductsClient
{
    Task<List<ProductDto>> ListProductsAsync(string? orderType = null);

    // The work by the hour, for the timer on an order (milestone 4).
    Task<List<ProductDto>> ListHourlyAsync();
}
