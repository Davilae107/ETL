using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using DataWarehouseETL.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DataWarehouseETL.Services.Extraction;

public class CsvExtractionService : IDataExtractionService
{
    private readonly ILogger<CsvExtractionService> _logger;
    private readonly string _csvFolder;

    public CsvExtractionService(ILogger<CsvExtractionService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _csvFolder = configuration["ETLSettings:CsvFolder"] 
            ?? throw new ArgumentNullException("ETLSettings:CsvFolder no está configurado");
    }

    public async Task<List<Customer>> ExtractCustomersAsync()
    {
        var customers = new List<Customer>();
        var filePath = Path.Combine(_csvFolder, "customers.csv");

        try
        {
            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Archivo CSV de clientes no encontrado: {FilePath}", filePath);
                return customers;
            }

            using var reader = new StreamReader(filePath);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null,
                MissingFieldFound = null
            });

            var records = csv.GetRecords<dynamic>();
            
            foreach (var record in records)
            {
                customers.Add(new Customer
                {
                    Codigo_Cliente = record.Codigo_Cliente,
                    Nombre = record.Nombre,
                    Apellido = record.Apellido,
                    Email = record.Email,
                    Telefono = record.Telefono,
                    Direccion = record.Direccion,
                    Ciudad = record.Ciudad,
                    Pais = record.Pais,
                    Fecha_Registro = DateTime.Now
                });
            }

            _logger.LogInformation("CSV: {Count} clientes extraídos", customers.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al extraer clientes desde CSV: {Message}", ex.Message);
        }

        return await Task.FromResult(customers);
    }

    public async Task<List<Product>> ExtractProductsAsync()
    {
        var products = new List<Product>();
        var filePath = Path.Combine(_csvFolder, "products.csv");

        try
        {
            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Archivo CSV de productos no encontrado: {FilePath}", filePath);
                return products;
            }

            using var reader = new StreamReader(filePath);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null,
                MissingFieldFound = null
            });

            var records = csv.GetRecords<dynamic>();
            
            foreach (var record in records)
            {
                products.Add(new Product
                {
                    Codigo_Producto = record.Codigo_Producto,
                    Nombre = record.Nombre,
                    Descripcion = record.Descripcion,
                    Categoria = record.Categoria,
                    Subcategoria = record.Subcategoria,
                    Precio_Base = decimal.Parse(record.Precio_Base.ToString()),
                    Unidad_Medida = record.Unidad_Medida,
                    Stock_Disponible = int.Parse(record.Stock_Disponible.ToString()),
                    Fecha_Creacion = DateTime.Now,
                    Estado = true
                });
            }

            _logger.LogInformation("CSV: {Count} productos extraídos", products.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al extraer productos desde CSV: {Message}", ex.Message);
        }

        return await Task.FromResult(products);
    }

    public async Task<List<Sale>> ExtractSalesAsync()
    {
        var sales = new List<Sale>();
        var filePath = Path.Combine(_csvFolder, "sales.csv");

        try
        {
            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Archivo CSV de ventas no encontrado: {FilePath}", filePath);
                return sales;
            }

            using var reader = new StreamReader(filePath);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HeaderValidated = null,
                MissingFieldFound = null
            });

            var records = csv.GetRecords<dynamic>();
            
            foreach (var record in records)
            {
                var cantidad = int.Parse(record.Cantidad.ToString());
                var precioUnitario = decimal.Parse(record.Precio_Unitario.ToString());
                var descuentoLinea = decimal.Parse(record.Descuento_Linea.ToString());

                sales.Add(new Sale
                {
                    Numero_Factura = record.Numero_Factura,
                    Codigo_Cliente = record.Codigo_Cliente,
                    Codigo_Producto = record.Codigo_Producto,
                    Cantidad = cantidad,
                    Precio_Unitario = precioUnitario,
                    Descuento_Linea = descuentoLinea,
                    Total_Linea = cantidad * precioUnitario - descuentoLinea,
                    Fecha_Venta = DateTime.Parse(record.Fecha_Venta.ToString())
                });
            }

            _logger.LogInformation("CSV: {Count} ventas extraídas", sales.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al extraer ventas desde CSV: {Message}", ex.Message);
        }

        return await Task.FromResult(sales);
    }
}
