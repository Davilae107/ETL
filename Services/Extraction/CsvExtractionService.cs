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
                // Mapear desde el formato del CSV (inglés o español)
                IDictionary<string, object> recordDict = record as IDictionary<string, object>;
                
                customers.Add(new Customer
                {
                    Codigo_Cliente = GetValue(recordDict, "Codigo_Cliente", "CustomerID"),
                    Nombre = GetValue(recordDict, "Nombre", "FirstName"),
                    Apellido = GetValue(recordDict, "Apellido", "LastName"),
                    Email = GetValue(recordDict, "Email"),
                    Telefono = GetValue(recordDict, "Telefono", "Phone"),
                    Direccion = GetValue(recordDict, "Direccion", "Address", ""),
                    Ciudad = GetValue(recordDict, "Ciudad", "City", ""),
                    Pais = GetValue(recordDict, "Pais", "Country", ""),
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
                // Mapear desde el formato del CSV (inglés o español)
                IDictionary<string, object>? recordDict = record as IDictionary<string, object>;
                
                products.Add(new Product
                {
                    Codigo_Producto = GetValue(recordDict, "Codigo_Producto", "ProductID"),
                    Nombre = GetValue(recordDict, "Nombre", "ProductName"),
                    Descripcion = GetValue(recordDict, "Descripcion", "Description", ""),
                    Categoria = GetValue(recordDict, "Categoria", "Category", ""),
                    Subcategoria = GetValue(recordDict, "Subcategoria", "Subcategory", ""),
                    Precio_Base = decimal.TryParse(GetValue(recordDict, "Precio_Base", "Price"), out var precio) ? precio : 0m,
                    Unidad_Medida = GetValue(recordDict, "Unidad_Medida", "Unit", "UNIDAD"),
                    Stock_Disponible = int.TryParse(GetValue(recordDict, "Stock_Disponible", "Stock"), out var stock) ? stock : 0,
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

    // Método helper para obtener valores de columnas con nombres alternativos
    private string GetValue(IDictionary<string, object>? dict, params string[] keys)
    {
        if (dict == null) return string.Empty;

        foreach (var key in keys)
        {
            if (dict.ContainsKey(key) && dict[key] != null)
            {
                return dict[key].ToString() ?? string.Empty;
            }
        }

        return string.Empty;
    }
}
