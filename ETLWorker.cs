using DataWarehouseETL.Repositories;
using DataWarehouseETL.Services.Extraction;
using DataWarehouseETL.Services.Load;
using DataWarehouseETL.Services.Transform;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DataWarehouseETL;

public class ETLWorker : BackgroundService
{
    private readonly ILogger<ETLWorker> _logger;
    private readonly IConfiguration _configuration;
    private readonly CsvExtractionService _csvExtraction;
    private readonly ApiExtractionService _apiExtraction;
    private readonly DatabaseExtractionService _dbExtraction;
    private readonly DataTransformationService _transformation;
    private readonly DataLoadService _loadService;
    private readonly DataWarehouseRepository _repository;
    private readonly int _intervalMinutes;

    public ETLWorker(
        ILogger<ETLWorker> logger,
        IConfiguration configuration,
        CsvExtractionService csvExtraction,
        ApiExtractionService apiExtraction,
        DatabaseExtractionService dbExtraction,
        DataTransformationService transformation,
        DataLoadService loadService,
        DataWarehouseRepository repository)
    {
        _logger = logger;
        _configuration = configuration;
        _csvExtraction = csvExtraction;
        _apiExtraction = apiExtraction;
        _dbExtraction = dbExtraction;
        _transformation = transformation;
        _loadService = loadService;
        _repository = repository;
        
        _intervalMinutes = _configuration.GetValue<int>("ETLSettings:IntervalMinutes", 60);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ETL Worker Service iniciado a las: {Time}", DateTimeOffset.Now);
        _logger.LogInformation("Intervalo de ejecución: {Minutes} minutos", _intervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation("========================================");
                _logger.LogInformation("Iniciando proceso ETL a las: {Time}", DateTimeOffset.Now);
                _logger.LogInformation("========================================");

                await ExecuteETLProcessAsync(stoppingToken);

                _logger.LogInformation("========================================");
                _logger.LogInformation("Proceso ETL completado a las: {Time}", DateTimeOffset.Now);
                _logger.LogInformation("Próxima ejecución en {Minutes} minutos", _intervalMinutes);
                _logger.LogInformation("========================================");

                await Task.Delay(TimeSpan.FromMinutes(_intervalMinutes), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crítico en el proceso ETL: {Message}", ex.Message);
                
                // Esperar antes de reintentar en caso de error
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        _logger.LogInformation("ETL Worker Service detenido a las: {Time}", DateTimeOffset.Now);
    }

    private async Task ExecuteETLProcessAsync(CancellationToken stoppingToken)
    {
        // ==================== EXTRACT ====================
        _logger.LogInformation("[EXTRACT] Iniciando extracción de datos...");

        // Obtener IDs de fuentes de datos
        int csvSourceId = await _repository.GetDataSourceIdByTypeAsync("CSV");
        int apiSourceId = await _repository.GetDataSourceIdByTypeAsync("API");
        int dbSourceId = await _repository.GetDataSourceIdByTypeAsync("Database");

        if (csvSourceId == 0 || apiSourceId == 0 || dbSourceId == 0)
        {
            _logger.LogError("No se pudieron obtener los IDs de las fuentes de datos. Proceso ETL abortado.");
            return;
        }

        // Extracción desde CSV
        var csvCustomers = await _csvExtraction.ExtractCustomersAsync();
        var csvProducts = await _csvExtraction.ExtractProductsAsync();
        var csvSales = await _csvExtraction.ExtractSalesAsync();

        // Extracción desde API
        var apiCustomers = await _apiExtraction.ExtractCustomersAsync();
        var apiProducts = await _apiExtraction.ExtractProductsAsync();

        // Extracción desde Database
        var dbSales = await _dbExtraction.ExtractSalesAsync();

        int totalExtracted = csvCustomers.Count + csvProducts.Count + csvSales.Count +
                            apiCustomers.Count + apiProducts.Count + dbSales.Count;

        _logger.LogInformation("[EXTRACT] Extracción completada: {Total} registros totales", totalExtracted);

        if (stoppingToken.IsCancellationRequested)
            return;

        // ==================== TRANSFORM ====================
        _logger.LogInformation("[TRANSFORM] Iniciando transformación de datos...");

        var transformedCsvCustomers = _transformation.TransformCustomers(csvCustomers, csvSourceId);
        var transformedApiCustomers = _transformation.TransformCustomers(apiCustomers, apiSourceId);

        var transformedCsvProducts = _transformation.TransformProducts(csvProducts, csvSourceId);
        var transformedApiProducts = _transformation.TransformProducts(apiProducts, apiSourceId);

        var transformedCsvSales = _transformation.TransformSales(csvSales, csvSourceId);
        var transformedDbSales = _transformation.TransformSales(dbSales, dbSourceId);

        int totalTransformed = transformedCsvCustomers.Count + transformedApiCustomers.Count +
                              transformedCsvProducts.Count + transformedApiProducts.Count +
                              transformedCsvSales.Count + transformedDbSales.Count;

        _logger.LogInformation("[TRANSFORM] Transformación completada: {Total} registros validados", totalTransformed);

        if (stoppingToken.IsCancellationRequested)
            return;

        // ==================== LOAD ====================
        _logger.LogInformation("[LOAD] Iniciando carga de datos al Data Warehouse...");

        int totalLoaded = 0;

        // Cargar clientes (primero CSV, luego API para actualizar)
        int customersLoaded = await _loadService.LoadCustomersAsync(transformedCsvCustomers);
        totalLoaded += customersLoaded;

        customersLoaded = await _loadService.LoadCustomersAsync(transformedApiCustomers);
        totalLoaded += customersLoaded;

        // Cargar productos (primero CSV, luego API para actualizar)
        int productsLoaded = await _loadService.LoadProductsAsync(transformedCsvProducts);
        totalLoaded += productsLoaded;

        productsLoaded = await _loadService.LoadProductsAsync(transformedApiProducts);
        totalLoaded += productsLoaded;

        // Cargar ventas (CSV y Database)
        int salesLoaded = await _loadService.LoadSalesAsync(transformedCsvSales);
        totalLoaded += salesLoaded;

        salesLoaded = await _loadService.LoadSalesAsync(transformedDbSales);
        totalLoaded += salesLoaded;

        _logger.LogInformation("[LOAD] Carga completada: {Total} registros insertados/actualizados", totalLoaded);

        // ==================== RESUMEN ====================
        _logger.LogInformation("");
        _logger.LogInformation("===== RESUMEN DEL PROCESO ETL =====");
        _logger.LogInformation("Registros extraídos:    {Extracted}", totalExtracted);
        _logger.LogInformation("Registros transformados: {Transformed}", totalTransformed);
        _logger.LogInformation("Registros cargados:      {Loaded}", totalLoaded);
        _logger.LogInformation("===================================");
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ETL Worker Service deteniéndose gracefully...");
        await base.StopAsync(stoppingToken);
    }
}
