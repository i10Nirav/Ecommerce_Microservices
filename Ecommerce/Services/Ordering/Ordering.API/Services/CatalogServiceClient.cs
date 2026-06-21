using Shared.Contracts;

namespace Ordering.API.Services;

public interface ICatalogServiceClient
{
    Task<ProductDto?> GetProductAsync(Guid productId);
    Task<bool> ReserveStockAsync(Guid productId, int quantity);
}

public class CatalogServiceClient : ICatalogServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CatalogServiceClient> _logger;

    public CatalogServiceClient(HttpClient httpClient, ILogger<CatalogServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ProductDto?> GetProductAsync(Guid productId)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<ProductDto>($"/api/products/{productId}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch product {ProductId} from Catalog.API", productId);
            return null;
        }
    }

    public async Task<bool> ReserveStockAsync(Guid productId, int quantity)
    {
        var response = await _httpClient.PostAsync(
            $"/api/products/{productId}/reserve?quantity={quantity}", content: null);
        return response.IsSuccessStatusCode;
    }
}
