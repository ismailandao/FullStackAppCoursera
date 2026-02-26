using System.Net.Http.Json;

namespace ClientApp.Services;

public class ProductService
{
    private readonly HttpClient _http;
    private readonly IClientCacheService _cache;
    
    private const string ProductsCacheKey = "products_list";

    public ProductService(HttpClient http, IClientCacheService cache)
    {
        _http = http;
        _cache = cache;
    }

    public async Task<ProductResult> GetProductsAsync(bool forceRefresh = false)
    {
        try
        {
            var result = await _cache.GetOrFetchAsync(
                ProductsCacheKey,
                async ct => await _http.GetFromJsonAsync<Product[]>("api/products", ct),
                forceRefresh);

            return new ProductResult 
            { 
                Products = result.Data, 
                FromCache = result.FromCache 
            };
        }
        catch (TaskCanceledException)
        {
            throw new ProductServiceException("The request timed out. Please check your connection and try again.");
        }
        catch (HttpRequestException ex)
        {
            throw new ProductServiceException($"Failed to connect to the server: {ex.Message}");
        }
        catch (System.Text.Json.JsonException ex)
        {
            throw new ProductServiceException($"Failed to parse the server response: {ex.Message}");
        }
    }

    public void InvalidateCache()
    {
        _cache.Invalidate(ProductsCacheKey);
    }
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Price { get; set; }
    public int Stock { get; set; }
}

public class ProductResult
{
    public Product[]? Products { get; set; }
    public bool FromCache { get; set; }
}

public class ProductServiceException : Exception
{
    public ProductServiceException(string message) : base(message) { }
}
