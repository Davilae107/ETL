using System.Net;
using System.Text.Json;
using DataWarehouseETL.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DataWarehouseETL.Services.Extraction;

public class ApiExtractionService : IDataExtractionService
{
    private readonly ILogger<ApiExtractionService> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _apiBaseUrl;
    private const int MaxRetries = 3;
    private const int RetryDelayMilliseconds = 2000;

    public ApiExtractionService(
        ILogger<ApiExtractionService> logger, 
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _logger = logger;
        _httpClient = httpClient;
        _apiBaseUrl = configuration["ETLSettings:ApiBaseUrl"] 
            ?? throw new ArgumentNullException("ETLSettings:ApiBaseUrl no está configurado");
        
        _httpClient.BaseAddress = new Uri(_apiBaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<List<Customer>> ExtractCustomersAsync()
    {
        var customers = new List<Customer>();
        var endpoint = "/api/Customers";

        try
        {
            var response = await ExecuteWithRetryAsync(endpoint);
            
            if (response != null && response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                customers = JsonSerializer.Deserialize<List<Customer>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<Customer>();

                _logger.LogInformation("API: {Count} clientes extraídos", customers.Count);
            }
            else if (response != null)
            {
                _logger.LogWarning("API retornó código {StatusCode} para clientes", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al conectar con API (clientes): {Message}", ex.Message);
        }

        return customers;
    }

    public async Task<List<Product>> ExtractProductsAsync()
    {
        var products = new List<Product>();
        var endpoint = "/api/Products";

        try
        {
            var response = await ExecuteWithRetryAsync(endpoint);
            
            if (response != null && response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                products = JsonSerializer.Deserialize<List<Product>>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<Product>();

                _logger.LogInformation("API: {Count} productos extraídos", products.Count);
            }
            else if (response != null)
            {
                _logger.LogWarning("API retornó código {StatusCode} para productos", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al conectar con API (productos): {Message}", ex.Message);
        }

        return products;
    }

    public async Task<List<Sale>> ExtractSalesAsync()
    {
        // Las ventas no se extraen desde la API según especificaciones
        return await Task.FromResult(new List<Sale>());
    }

    private async Task<HttpResponseMessage?> ExecuteWithRetryAsync(string endpoint)
    {
        HttpResponseMessage? response = null;
        
        for (int attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                _logger.LogInformation("Intento {Attempt} de {MaxRetries} para endpoint: {Endpoint}", 
                    attempt, MaxRetries, endpoint);

                response = await _httpClient.GetAsync(endpoint);

                if (response.IsSuccessStatusCode)
                {
                    return response;
                }

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    _logger.LogWarning("Endpoint no encontrado (404): {Endpoint}", endpoint);
                    return response;
                }

                if (attempt < MaxRetries)
                {
                    _logger.LogWarning("Intento {Attempt} falló con código {StatusCode}. Reintentando en {Delay}ms...", 
                        attempt, response.StatusCode, RetryDelayMilliseconds);
                    await Task.Delay(RetryDelayMilliseconds);
                }
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogWarning("Timeout en intento {Attempt}: {Message}", attempt, ex.Message);
                
                if (attempt < MaxRetries)
                {
                    await Task.Delay(RetryDelayMilliseconds);
                }
                else
                {
                    throw;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning("Error HTTP en intento {Attempt}: {Message}", attempt, ex.Message);
                
                if (attempt < MaxRetries)
                {
                    await Task.Delay(RetryDelayMilliseconds);
                }
                else
                {
                    throw;
                }
            }
        }

        return response;
    }
}
