using System.Data;
using System.Data.SqlClient;
using DataWarehouseETL.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DataWarehouseETL.Repositories;

public class DataWarehouseRepository
{
    private readonly ILogger<DataWarehouseRepository> _logger;
    private readonly string _connectionString;

    public DataWarehouseRepository(ILogger<DataWarehouseRepository> logger, IConfiguration configuration)
    {
        _logger = logger;
        _connectionString = configuration.GetConnectionString("DataWarehouse") 
            ?? throw new ArgumentNullException("ConnectionString 'DataWarehouse' no está configurada");
    }

    public async Task<int> GetDataSourceIdByTypeAsync(string tipo)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID_Fuente FROM DataSources WHERE Tipo = @Tipo AND Estado = 1";
            
            using var command = new SqlCommand(query, connection);
            command.Parameters.Add("@Tipo", SqlDbType.NVarChar, 50).Value = tipo;

            var result = await command.ExecuteScalarAsync();
            
            if (result != null && result != DBNull.Value)
            {
                return Convert.ToInt32(result);
            }

            _logger.LogWarning("No se encontró fuente de datos activa para tipo: {Tipo}", tipo);
            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener ID de fuente de datos para tipo {Tipo}: {Message}", tipo, ex.Message);
            throw;
        }
    }

    public async Task<int> UpsertCustomerAsync(Customer customer)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Verificar si el cliente ya existe
            var checkQuery = "SELECT ID_Cliente FROM Customers WHERE Codigo_Cliente = @CodigoCliente";
            
            using var checkCommand = new SqlCommand(checkQuery, connection);
            checkCommand.Parameters.Add("@CodigoCliente", SqlDbType.NVarChar, 20).Value = customer.Codigo_Cliente;

            var existingId = await checkCommand.ExecuteScalarAsync();

            if (existingId != null && existingId != DBNull.Value)
            {
                // UPDATE
                var updateQuery = @"
                    UPDATE Customers SET
                        Nombre = @Nombre,
                        Apellido = @Apellido,
                        Email = @Email,
                        Telefono = @Telefono,
                        Direccion = @Direccion,
                        Ciudad = @Ciudad,
                        Pais = @Pais,
                        ID_Fuente = @IDFuente
                    WHERE Codigo_Cliente = @CodigoCliente";

                using var updateCommand = new SqlCommand(updateQuery, connection);
                AddCustomerParameters(updateCommand, customer);

                await updateCommand.ExecuteNonQueryAsync();
                return Convert.ToInt32(existingId);
            }
            else
            {
                // INSERT
                var insertQuery = @"
                    INSERT INTO Customers (Codigo_Cliente, Nombre, Apellido, Email, Telefono, Direccion, Ciudad, Pais, Fecha_Registro, ID_Fuente)
                    VALUES (@CodigoCliente, @Nombre, @Apellido, @Email, @Telefono, @Direccion, @Ciudad, @Pais, @FechaRegistro, @IDFuente);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                using var insertCommand = new SqlCommand(insertQuery, connection);
                AddCustomerParameters(insertCommand, customer);
                insertCommand.Parameters.Add("@FechaRegistro", SqlDbType.DateTime2).Value = customer.Fecha_Registro;

                var newId = await insertCommand.ExecuteScalarAsync();
                return Convert.ToInt32(newId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al insertar/actualizar cliente {Codigo}: {Message}", 
                customer.Codigo_Cliente, ex.Message);
            throw;
        }
    }

    public async Task<int> UpsertProductAsync(Product product)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Verificar si el producto ya existe
            var checkQuery = "SELECT ID_Producto FROM Products WHERE Codigo_Producto = @CodigoProducto";
            
            using var checkCommand = new SqlCommand(checkQuery, connection);
            checkCommand.Parameters.Add("@CodigoProducto", SqlDbType.NVarChar, 50).Value = product.Codigo_Producto;

            var existingId = await checkCommand.ExecuteScalarAsync();

            if (existingId != null && existingId != DBNull.Value)
            {
                // UPDATE
                var updateQuery = @"
                    UPDATE Products SET
                        Nombre = @Nombre,
                        Descripcion = @Descripcion,
                        Categoria = @Categoria,
                        Subcategoria = @Subcategoria,
                        Precio_Base = @PrecioBase,
                        Unidad_Medida = @UnidadMedida,
                        Stock_Disponible = @StockDisponible,
                        Estado = @Estado,
                        ID_Fuente = @IDFuente
                    WHERE Codigo_Producto = @CodigoProducto";

                using var updateCommand = new SqlCommand(updateQuery, connection);
                AddProductParameters(updateCommand, product);

                await updateCommand.ExecuteNonQueryAsync();
                return Convert.ToInt32(existingId);
            }
            else
            {
                // INSERT
                var insertQuery = @"
                    INSERT INTO Products (Codigo_Producto, Nombre, Descripcion, Categoria, Subcategoria, Precio_Base, Unidad_Medida, Stock_Disponible, Fecha_Creacion, Estado, ID_Fuente)
                    VALUES (@CodigoProducto, @Nombre, @Descripcion, @Categoria, @Subcategoria, @PrecioBase, @UnidadMedida, @StockDisponible, @FechaCreacion, @Estado, @IDFuente);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                using var insertCommand = new SqlCommand(insertQuery, connection);
                AddProductParameters(insertCommand, product);
                insertCommand.Parameters.Add("@FechaCreacion", SqlDbType.DateTime2).Value = product.Fecha_Creacion;

                var newId = await insertCommand.ExecuteScalarAsync();
                return Convert.ToInt32(newId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al insertar/actualizar producto {Codigo}: {Message}", 
                product.Codigo_Producto, ex.Message);
            throw;
        }
    }

    public async Task<int> InsertInvoiceAsync(Invoice invoice)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Verificar si la factura ya existe
            var checkQuery = "SELECT ID_Factura FROM Invoices WHERE Numero_Factura = @NumeroFactura";
            
            using var checkCommand = new SqlCommand(checkQuery, connection);
            checkCommand.Parameters.Add("@NumeroFactura", SqlDbType.NVarChar, 50).Value = invoice.Numero_Factura;

            var existingId = await checkCommand.ExecuteScalarAsync();

            if (existingId != null && existingId != DBNull.Value)
            {
                return Convert.ToInt32(existingId);
            }

            // INSERT
            var insertQuery = @"
                INSERT INTO Invoices (Numero_Factura, ID_Cliente, Fecha_Factura, Subtotal, Impuestos, Descuentos, Total_General, Estado_Factura, Metodo_Pago, ID_Fuente)
                VALUES (@NumeroFactura, @IDCliente, @FechaFactura, @Subtotal, @Impuestos, @Descuentos, @TotalGeneral, @EstadoFactura, @MetodoPago, @IDFuente);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using var insertCommand = new SqlCommand(insertQuery, connection);
            insertCommand.Parameters.Add("@NumeroFactura", SqlDbType.NVarChar, 50).Value = invoice.Numero_Factura;
            insertCommand.Parameters.Add("@IDCliente", SqlDbType.Int).Value = invoice.ID_Cliente;
            insertCommand.Parameters.Add("@FechaFactura", SqlDbType.DateTime2).Value = invoice.Fecha_Factura;
            insertCommand.Parameters.Add("@Subtotal", SqlDbType.Decimal).Value = invoice.Subtotal;
            insertCommand.Parameters.Add("@Impuestos", SqlDbType.Decimal).Value = invoice.Impuestos;
            insertCommand.Parameters.Add("@Descuentos", SqlDbType.Decimal).Value = invoice.Descuentos;
            insertCommand.Parameters.Add("@TotalGeneral", SqlDbType.Decimal).Value = invoice.Total_General;
            insertCommand.Parameters.Add("@EstadoFactura", SqlDbType.NVarChar, 30).Value = invoice.Estado_Factura;
            insertCommand.Parameters.Add("@MetodoPago", SqlDbType.NVarChar, 50).Value = invoice.Metodo_Pago;
            insertCommand.Parameters.Add("@IDFuente", SqlDbType.Int).Value = invoice.ID_Fuente;

            var newId = await insertCommand.ExecuteScalarAsync();
            return Convert.ToInt32(newId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al insertar factura {Numero}: {Message}", 
                invoice.Numero_Factura, ex.Message);
            throw;
        }
    }

    public async Task<int> InsertSaleAsync(Sale sale)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var insertQuery = @"
                INSERT INTO Sales (ID_Factura, ID_Producto, Cantidad, Precio_Unitario, Descuento_Linea, Fecha_Venta, ID_Fuente)
                VALUES (@IDFactura, @IDProducto, @Cantidad, @PrecioUnitario, @DescuentoLinea, @FechaVenta, @IDFuente);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using var insertCommand = new SqlCommand(insertQuery, connection);
            insertCommand.Parameters.Add("@IDFactura", SqlDbType.Int).Value = sale.ID_Factura;
            insertCommand.Parameters.Add("@IDProducto", SqlDbType.Int).Value = sale.ID_Producto;
            insertCommand.Parameters.Add("@Cantidad", SqlDbType.Int).Value = sale.Cantidad;
            insertCommand.Parameters.Add("@PrecioUnitario", SqlDbType.Decimal).Value = sale.Precio_Unitario;
            insertCommand.Parameters.Add("@DescuentoLinea", SqlDbType.Decimal).Value = sale.Descuento_Linea;
            insertCommand.Parameters.Add("@FechaVenta", SqlDbType.DateTime2).Value = sale.Fecha_Venta;
            insertCommand.Parameters.Add("@IDFuente", SqlDbType.Int).Value = sale.ID_Fuente;

            var newId = await insertCommand.ExecuteScalarAsync();
            return Convert.ToInt32(newId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al insertar venta: {Message}", ex.Message);
            throw;
        }
    }

    public async Task<int> GetCustomerIdByCodeAsync(string codigoCliente)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID_Cliente FROM Customers WHERE Codigo_Cliente = @CodigoCliente";
            
            using var command = new SqlCommand(query, connection);
            command.Parameters.Add("@CodigoCliente", SqlDbType.NVarChar, 20).Value = codigoCliente;

            var result = await command.ExecuteScalarAsync();
            
            if (result != null && result != DBNull.Value)
            {
                return Convert.ToInt32(result);
            }

            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener ID de cliente {Codigo}: {Message}", codigoCliente, ex.Message);
            throw;
        }
    }

    public async Task<int> GetProductIdByCodeAsync(string codigoProducto)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT ID_Producto FROM Products WHERE Codigo_Producto = @CodigoProducto";
            
            using var command = new SqlCommand(query, connection);
            command.Parameters.Add("@CodigoProducto", SqlDbType.NVarChar, 50).Value = codigoProducto;

            var result = await command.ExecuteScalarAsync();
            
            if (result != null && result != DBNull.Value)
            {
                return Convert.ToInt32(result);
            }

            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener ID de producto {Codigo}: {Message}", codigoProducto, ex.Message);
            throw;
        }
    }

    private void AddCustomerParameters(SqlCommand command, Customer customer)
    {
        command.Parameters.Add("@CodigoCliente", SqlDbType.NVarChar, 20).Value = customer.Codigo_Cliente;
        command.Parameters.Add("@Nombre", SqlDbType.NVarChar, 100).Value = customer.Nombre;
        command.Parameters.Add("@Apellido", SqlDbType.NVarChar, 100).Value = customer.Apellido;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 150).Value = 
            string.IsNullOrEmpty(customer.Email) ? DBNull.Value : customer.Email;
        command.Parameters.Add("@Telefono", SqlDbType.NVarChar, 20).Value = 
            string.IsNullOrEmpty(customer.Telefono) ? DBNull.Value : customer.Telefono;
        command.Parameters.Add("@Direccion", SqlDbType.NVarChar, 200).Value = 
            string.IsNullOrEmpty(customer.Direccion) ? DBNull.Value : customer.Direccion;
        command.Parameters.Add("@Ciudad", SqlDbType.NVarChar, 100).Value = 
            string.IsNullOrEmpty(customer.Ciudad) ? DBNull.Value : customer.Ciudad;
        command.Parameters.Add("@Pais", SqlDbType.NVarChar, 100).Value = 
            string.IsNullOrEmpty(customer.Pais) ? DBNull.Value : customer.Pais;
        command.Parameters.Add("@IDFuente", SqlDbType.Int).Value = customer.ID_Fuente;
    }

    private void AddProductParameters(SqlCommand command, Product product)
    {
        command.Parameters.Add("@CodigoProducto", SqlDbType.NVarChar, 50).Value = product.Codigo_Producto;
        command.Parameters.Add("@Nombre", SqlDbType.NVarChar, 200).Value = product.Nombre;
        command.Parameters.Add("@Descripcion", SqlDbType.NText).Value = 
            string.IsNullOrEmpty(product.Descripcion) ? DBNull.Value : product.Descripcion;
        command.Parameters.Add("@Categoria", SqlDbType.NVarChar, 100).Value = 
            string.IsNullOrEmpty(product.Categoria) ? DBNull.Value : product.Categoria;
        command.Parameters.Add("@Subcategoria", SqlDbType.NVarChar, 100).Value = 
            string.IsNullOrEmpty(product.Subcategoria) ? DBNull.Value : product.Subcategoria;
        command.Parameters.Add("@PrecioBase", SqlDbType.Decimal).Value = product.Precio_Base;
        command.Parameters.Add("@UnidadMedida", SqlDbType.NVarChar, 20).Value = 
            string.IsNullOrEmpty(product.Unidad_Medida) ? DBNull.Value : product.Unidad_Medida;
        command.Parameters.Add("@StockDisponible", SqlDbType.Int).Value = product.Stock_Disponible;
        command.Parameters.Add("@Estado", SqlDbType.Bit).Value = product.Estado;
        command.Parameters.Add("@IDFuente", SqlDbType.Int).Value = product.ID_Fuente;
    }
}
