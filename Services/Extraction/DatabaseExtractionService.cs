using System.Data.SqlClient;
using DataWarehouseETL.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DataWarehouseETL.Services.Extraction;

public class DatabaseExtractionService : IDataExtractionService
{
    private readonly ILogger<DatabaseExtractionService> _logger;
    private readonly string _externalDbConnection;

    public DatabaseExtractionService(
        ILogger<DatabaseExtractionService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _externalDbConnection = configuration["ETLSettings:ExternalDbConnection"] 
            ?? throw new ArgumentNullException("ETLSettings:ExternalDbConnection no está configurado");
    }

    public async Task<List<Customer>> ExtractCustomersAsync()
    {
        // Los clientes no se extraen desde la base de datos externa según especificaciones
        return await Task.FromResult(new List<Customer>());
    }

    public async Task<List<Product>> ExtractProductsAsync()
    {
        // Los productos no se extraen desde la base de datos externa según especificaciones
        return await Task.FromResult(new List<Product>());
    }

    public async Task<List<Sale>> ExtractSalesAsync()
    {
        var sales = new List<Sale>();

        try
        {
            using var connection = new SqlConnection(_externalDbConnection);
            await connection.OpenAsync();

            // Extraer ventas históricas de años anteriores desde la tabla Sales
            var query = @"
                SELECT 
                    s.ID_Venta,
                    i.Numero_Factura,
                    c.Codigo_Cliente,
                    p.Codigo_Producto,
                    s.Cantidad,
                    s.Precio_Unitario,
                    s.Descuento_Linea,
                    s.Total_Linea,
                    i.Fecha_Factura
                FROM Sales s
                INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
                INNER JOIN Customers c ON i.ID_Cliente = c.ID_Cliente
                INNER JOIN Products p ON s.ID_Producto = p.ID_Producto
                WHERE YEAR(i.Fecha_Factura) < YEAR(GETDATE())";

            using var command = new SqlCommand(query, connection);
            command.CommandTimeout = 120; // 2 minutos para consultas grandes

            using var reader = await command.ExecuteReaderAsync();
            
            while (await reader.ReadAsync())
            {
                var cantidad = reader.GetInt32(reader.GetOrdinal("Cantidad"));
                var precioUnitario = reader.GetDecimal(reader.GetOrdinal("Precio_Unitario"));
                var descuentoLinea = reader.IsDBNull(reader.GetOrdinal("Descuento_Linea")) 
                    ? 0m 
                    : reader.GetDecimal(reader.GetOrdinal("Descuento_Linea"));
                var totalLinea = reader.GetDecimal(reader.GetOrdinal("Total_Linea"));

                sales.Add(new Sale
                {
                    Numero_Factura = reader.GetString(reader.GetOrdinal("Numero_Factura")),
                    Codigo_Cliente = reader.GetString(reader.GetOrdinal("Codigo_Cliente")),
                    Codigo_Producto = reader.GetString(reader.GetOrdinal("Codigo_Producto")),
                    Cantidad = cantidad,
                    Precio_Unitario = precioUnitario,
                    Descuento_Linea = descuentoLinea,
                    Total_Linea = totalLinea,
                    Fecha_Venta = reader.GetDateTime(reader.GetOrdinal("Fecha_Factura"))
                });
            }

            _logger.LogInformation("Database: {Count} ventas históricas extraídas de años anteriores", sales.Count);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Error SQL al extraer ventas históricas: {Message}", ex.Message);
            _logger.LogWarning("Verifica que las tablas Sales, Invoices, Customers y Products existan con las relaciones correctas.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al extraer ventas históricas: {Message}", ex.Message);
        }

        return sales;
    }
}
