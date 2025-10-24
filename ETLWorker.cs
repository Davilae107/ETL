using DataWarehouseETL.Repositories;
using DataWarehouseETL.Services.Analysis;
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
    private readonly SalesAnalysisService _analysisService;
    private readonly int _intervalMinutes;

    public ETLWorker(
        ILogger<ETLWorker> logger,
        IConfiguration configuration,
        CsvExtractionService csvExtraction,
        ApiExtractionService apiExtraction,
        DatabaseExtractionService dbExtraction,
        DataTransformationService transformation,
        DataLoadService loadService,
        DataWarehouseRepository repository,
        SalesAnalysisService analysisService)
    {
        _logger = logger;
        _configuration = configuration;
        _csvExtraction = csvExtraction;
        _apiExtraction = apiExtraction;
        _dbExtraction = dbExtraction;
        _transformation = transformation;
        _loadService = loadService;
        _repository = repository;
        _analysisService = analysisService;
        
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
                _logger.LogInformation("Iniciando proceso ETL a las: {Time}", DateTimeOffset.Now);

                await ExecuteETLProcessAsync(stoppingToken);

                _logger.LogInformation("Proceso ETL completado a las: {Time}", DateTimeOffset.Now);
                _logger.LogInformation("Próxima ejecución en {Minutes} minutos", _intervalMinutes);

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

        // ==================== ANÁLISIS ====================
        _logger.LogInformation("");
        _logger.LogInformation("║         ANÁLISIS DE VENTAS - DATA WAREHOUSE                    ║");

        var report = await _analysisService.GenerateAnalysisReportAsync();

        // Pregunta 1: ¿Cuál es el total de ventas global?
        _logger.LogInformation("");
        _logger.LogInformation("📊 TOTAL DE VENTAS GLOBAL:");
        _logger.LogInformation("   💰 ${Total:N2}", report.TotalVentasGlobal);

        // Pregunta 2: ¿Cuál es el promedio de ventas por transacción?
        _logger.LogInformation("");
        _logger.LogInformation("📈 PROMEDIO DE VENTAS POR TRANSACCIÓN:");
        _logger.LogInformation("   💵 ${Promedio:N2}", report.PromedioVentasPorTransaccion);
        _logger.LogInformation("   📦 Total de transacciones: {Total}", report.TotalTransacciones);

        // Pregunta 3: ¿Cuántas ventas totales se realizaron en un periodo específico?
        _logger.LogInformation("");
        _logger.LogInformation("📅 VENTAS POR PERIODO (Últimos 12 meses):");
        var periodosOrdenados = report.VentasPorPeriodo
            .OrderByDescending(p => $"{p.Value.Anio}-{p.Value.Mes:D2}")
            .Take(12);
        
        foreach (var periodo in periodosOrdenados)
        {
            var nombreMes = new DateTime(periodo.Value.Anio, periodo.Value.Mes, 1).ToString("MMMM yyyy");
            _logger.LogInformation("   • {Mes}: {Transacciones} transacciones → ${Total:N2}", 
                nombreMes, 
                periodo.Value.NumeroTransacciones, 
                periodo.Value.TotalVentas);
        }

        // Pregunta 4: ¿Cuál es el volumen de ventas por país, región o ciudad?
        _logger.LogInformation("");
        _logger.LogInformation("🌍 VOLUMEN DE VENTAS POR PAÍS (Top 10):");
        var topPaises = report.VentasPorPais.OrderByDescending(p => p.Value).Take(10);
        foreach (var pais in topPaises)
        {
            var porcentaje = report.TotalVentasGlobal > 0 
                ? (pais.Value / report.TotalVentasGlobal) * 100 
                : 0;
            _logger.LogInformation("   • {Pais}: ${Total:N2} ({Porcentaje:N2}%)", 
                pais.Key, 
                pais.Value, 
                porcentaje);
        }

        _logger.LogInformation("");
        _logger.LogInformation("🏙️  VOLUMEN DE VENTAS POR CIUDAD (Top 10):");
        var topCiudades = report.VentasPorCiudad.OrderByDescending(c => c.Value).Take(10);
        foreach (var ciudad in topCiudades)
        {
            var porcentaje = report.TotalVentasGlobal > 0 
                ? (ciudad.Value / report.TotalVentasGlobal) * 100 
                : 0;
            _logger.LogInformation("   • {Ciudad}: ${Total:N2} ({Porcentaje:N2}%)", 
                ciudad.Key, 
                ciudad.Value, 
                porcentaje);
        }

        // Estadísticas adicionales
        _logger.LogInformation("");
        _logger.LogInformation("📋 ESTADÍSTICAS GENERALES:");
        _logger.LogInformation("   👥 Total de clientes: {Total}", report.TotalClientes);
        _logger.LogInformation("   📦 Total de productos: {Total}", report.TotalProductos);
        _logger.LogInformation("   🧾 Total de facturas: {Total}", report.TotalTransacciones);

        // ==================== RESUMEN ====================
        _logger.LogInformation("");
        _logger.LogInformation("╔════════════════════════════════════════════════════════════════╗");
        _logger.LogInformation("║              RESUMEN DEL PROCESO ETL                           ║");
        _logger.LogInformation("╚════════════════════════════════════════════════════════════════╝");
        _logger.LogInformation("   📥 Registros extraídos:    {Extracted,10}", totalExtracted);
        _logger.LogInformation("   🔄 Registros transformados: {Transformed,10}", totalTransformed);
        _logger.LogInformation("   💾 Registros cargados:      {Loaded,10}", totalLoaded);
        _logger.LogInformation("╚════════════════════════════════════════════════════════════════╝");
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ETL Worker Service deteniéndose gracefully...");
        await base.StopAsync(stoppingToken);
    }
}
