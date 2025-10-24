using DataWarehouseETL;
using DataWarehouseETL.Repositories;
using DataWarehouseETL.Services.Analysis;
using DataWarehouseETL.Services.Extraction;
using DataWarehouseETL.Services.Load;
using DataWarehouseETL.Services.Transform;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((hostContext, services) =>
    {
        // Configurar HttpClient para ApiExtractionService
        services.AddHttpClient<ApiExtractionService>();

        // Registrar servicios de extracción
        services.AddSingleton<CsvExtractionService>();
        services.AddSingleton<DatabaseExtractionService>();
        // ApiExtractionService ya está registrado con AddHttpClient

        // Registrar servicio de transformación
        services.AddSingleton<DataTransformationService>();

        // Registrar repositorio y servicio de carga
        services.AddSingleton<DataWarehouseRepository>();
        services.AddSingleton<DataLoadService>();
        
        // Registrar servicio de análisis
        services.AddSingleton<SalesAnalysisService>();

        // Registrar el Worker Service
        services.AddHostedService<ETLWorker>();
    })
    .Build();

await host.RunAsync();
