using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DataWarehouseETL.Services.Analysis;

public class SalesAnalysisService
{
    private readonly ILogger<SalesAnalysisService> _logger;
    private readonly string _connectionString;

    public SalesAnalysisService(
        ILogger<SalesAnalysisService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _connectionString = configuration.GetConnectionString("DataWarehouse")
            ?? throw new ArgumentNullException("ConnectionString DataWarehouse no configurado");
    }

    public async Task<SalesAnalysisReport> GenerateAnalysisReportAsync()
    {
        var report = new SalesAnalysisReport();

        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // 1. Total de ventas global
            report.TotalVentasGlobal = await GetTotalVentasGlobalAsync(connection);

            // 2. Promedio de ventas por transacción
            report.PromedioVentasPorTransaccion = await GetPromedioVentasPorTransaccionAsync(connection);

            // 3. Ventas por periodo
            report.VentasPorPeriodo = await GetVentasPorPeriodoAsync(connection);

            // 4. Volumen de ventas por ubicación geográfica
            report.VentasPorPais = await GetVentasPorPaisAsync(connection);
            report.VentasPorCiudad = await GetVentasPorCiudadAsync(connection);

            // 5. Estadísticas adicionales
            report.TotalTransacciones = await GetTotalTransaccionesAsync(connection);
            report.TotalClientes = await GetTotalClientesAsync(connection);
            report.TotalProductos = await GetTotalProductosAsync(connection);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar reporte de análisis: {Message}", ex.Message);
        }

        return report;
    }

    private async Task<decimal> GetTotalVentasGlobalAsync(SqlConnection connection)
    {
        var query = @"
            SELECT ISNULL(SUM(s.Total_Linea), 0) as TotalVentas
            FROM Sales s";

        using var command = new SqlCommand(query, connection);
        var result = await command.ExecuteScalarAsync();
        return result != DBNull.Value ? Convert.ToDecimal(result) : 0;
    }

    private async Task<decimal> GetPromedioVentasPorTransaccionAsync(SqlConnection connection)
    {
        var query = @"
            SELECT ISNULL(AVG(TotalFactura), 0) as PromedioVenta
            FROM (
                SELECT SUM(s.Total_Linea) as TotalFactura
                FROM Sales s
                INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
                GROUP BY i.Numero_Factura
            ) as Facturas";

        using var command = new SqlCommand(query, connection);
        var result = await command.ExecuteScalarAsync();
        return result != DBNull.Value ? Convert.ToDecimal(result) : 0;
    }

    private async Task<Dictionary<string, VentasPeriodo>> GetVentasPorPeriodoAsync(SqlConnection connection)
    {
        var periodos = new Dictionary<string, VentasPeriodo>();

        var query = @"
            SELECT 
                YEAR(i.Fecha_Factura) as Anio,
                MONTH(i.Fecha_Factura) as Mes,
                COUNT(DISTINCT i.Numero_Factura) as NumeroTransacciones,
                SUM(s.Total_Linea) as TotalVentas
            FROM Sales s
            INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
            GROUP BY YEAR(i.Fecha_Factura), MONTH(i.Fecha_Factura)
            ORDER BY Anio DESC, Mes DESC";

        using var command = new SqlCommand(query, connection);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var anio = reader.GetInt32(0);
            var mes = reader.GetInt32(1);
            var key = $"{anio}-{mes:D2}";

            periodos[key] = new VentasPeriodo
            {
                Anio = anio,
                Mes = mes,
                NumeroTransacciones = reader.GetInt32(2),
                TotalVentas = reader.GetDecimal(3)
            };
        }

        return periodos;
    }

    private async Task<Dictionary<string, decimal>> GetVentasPorPaisAsync(SqlConnection connection)
    {
        var ventasPorPais = new Dictionary<string, decimal>();

        var query = @"
            SELECT 
                c.Pais,
                SUM(s.Total_Linea) as TotalVentas
            FROM Sales s
            INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
            INNER JOIN Customers c ON i.ID_Cliente = c.ID_Cliente
            WHERE c.Pais IS NOT NULL AND c.Pais <> ''
            GROUP BY c.Pais
            ORDER BY TotalVentas DESC";

        using var command = new SqlCommand(query, connection);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var pais = reader.GetString(0);
            var total = reader.GetDecimal(1);
            ventasPorPais[pais] = total;
        }

        return ventasPorPais;
    }

    private async Task<Dictionary<string, decimal>> GetVentasPorCiudadAsync(SqlConnection connection)
    {
        var ventasPorCiudad = new Dictionary<string, decimal>();

        var query = @"
            SELECT TOP 10
                c.Ciudad,
                SUM(s.Total_Linea) as TotalVentas
            FROM Sales s
            INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
            INNER JOIN Customers c ON i.ID_Cliente = c.ID_Cliente
            WHERE c.Ciudad IS NOT NULL AND c.Ciudad <> ''
            GROUP BY c.Ciudad
            ORDER BY TotalVentas DESC";

        using var command = new SqlCommand(query, connection);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var ciudad = reader.GetString(0);
            var total = reader.GetDecimal(1);
            ventasPorCiudad[ciudad] = total;
        }

        return ventasPorCiudad;
    }

    private async Task<int> GetTotalTransaccionesAsync(SqlConnection connection)
    {
        var query = "SELECT COUNT(*) FROM Invoices";
        using var command = new SqlCommand(query, connection);
        var result = await command.ExecuteScalarAsync();
        return result != DBNull.Value ? Convert.ToInt32(result) : 0;
    }

    private async Task<int> GetTotalClientesAsync(SqlConnection connection)
    {
        var query = "SELECT COUNT(*) FROM Customers";
        using var command = new SqlCommand(query, connection);
        var result = await command.ExecuteScalarAsync();
        return result != DBNull.Value ? Convert.ToInt32(result) : 0;
    }

    private async Task<int> GetTotalProductosAsync(SqlConnection connection)
    {
        var query = "SELECT COUNT(*) FROM Products";
        using var command = new SqlCommand(query, connection);
        var result = await command.ExecuteScalarAsync();
        return result != DBNull.Value ? Convert.ToInt32(result) : 0;
    }
}

public class SalesAnalysisReport
{
    public decimal TotalVentasGlobal { get; set; }
    public decimal PromedioVentasPorTransaccion { get; set; }
    public Dictionary<string, VentasPeriodo> VentasPorPeriodo { get; set; } = new();
    public Dictionary<string, decimal> VentasPorPais { get; set; } = new();
    public Dictionary<string, decimal> VentasPorCiudad { get; set; } = new();
    public int TotalTransacciones { get; set; }
    public int TotalClientes { get; set; }
    public int TotalProductos { get; set; }
}

public class VentasPeriodo
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public int NumeroTransacciones { get; set; }
    public decimal TotalVentas { get; set; }
}
