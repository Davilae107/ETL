using DataWarehouseETL.Models;
using DataWarehouseETL.Repositories;
using Microsoft.Extensions.Logging;

namespace DataWarehouseETL.Services.Load;

public class DataLoadService
{
    private readonly ILogger<DataLoadService> _logger;
    private readonly DataWarehouseRepository _repository;

    public DataLoadService(
        ILogger<DataLoadService> logger, 
        DataWarehouseRepository repository)
    {
        _logger = logger;
        _repository = repository;
    }

    public async Task<int> LoadCustomersAsync(List<Customer> customers)
    {
        int loadedCount = 0;

        try
        {
            foreach (var customer in customers)
            {
                try
                {
                    await _repository.UpsertCustomerAsync(customer);
                    loadedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al cargar cliente {Codigo}: {Message}", 
                        customer.Codigo_Cliente, ex.Message);
                }
            }

            _logger.LogInformation("Carga de clientes completada: {Count} registros", loadedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en carga de clientes: {Message}", ex.Message);
            throw;
        }

        return loadedCount;
    }

    public async Task<int> LoadProductsAsync(List<Product> products)
    {
        int loadedCount = 0;

        try
        {
            foreach (var product in products)
            {
                try
                {
                    await _repository.UpsertProductAsync(product);
                    loadedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al cargar producto {Codigo}: {Message}", 
                        product.Codigo_Producto, ex.Message);
                }
            }

            _logger.LogInformation("Carga de productos completada: {Count} registros", loadedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en carga de productos: {Message}", ex.Message);
            throw;
        }

        return loadedCount;
    }

    public async Task<int> LoadSalesAsync(List<Sale> sales)
    {
        int loadedCount = 0;

        try
        {
            // Agrupar ventas por factura
            var ventasPorFactura = sales.GroupBy(s => s.Numero_Factura);

            foreach (var facturaGroup in ventasPorFactura)
            {
                try
                {
                    var primeraVenta = facturaGroup.First();

                    // Obtener ID del cliente
                    int idCliente = await _repository.GetCustomerIdByCodeAsync(primeraVenta.Codigo_Cliente ?? string.Empty);
                    
                    if (idCliente == 0)
                    {
                        _logger.LogWarning("Cliente no encontrado para factura {Factura}: {Cliente}", 
                            primeraVenta.Numero_Factura, primeraVenta.Codigo_Cliente);
                        continue;
                    }

                    // Calcular totales de la factura
                    decimal subtotal = facturaGroup.Sum(v => v.Total_Linea);
                    decimal impuestos = subtotal * 0.18m; // 18% de impuestos por defecto
                    decimal descuentos = facturaGroup.Sum(v => v.Descuento_Linea);
                    decimal totalGeneral = subtotal + impuestos;

                    // Crear e insertar factura
                    var invoice = new Invoice
                    {
                        Numero_Factura = facturaGroup.Key ?? string.Empty,
                        ID_Cliente = idCliente,
                        Fecha_Factura = primeraVenta.Fecha_Venta,
                        Subtotal = subtotal,
                        Impuestos = impuestos,
                        Descuentos = descuentos,
                        Total_General = totalGeneral,
                        Estado_Factura = "Completada",
                        Metodo_Pago = "Efectivo",
                        ID_Fuente = primeraVenta.ID_Fuente
                    };

                    int idFactura = await _repository.InsertInvoiceAsync(invoice);

                    // Insertar líneas de venta
                    foreach (var venta in facturaGroup)
                    {
                        int idProducto = await _repository.GetProductIdByCodeAsync(venta.Codigo_Producto ?? string.Empty);
                        
                        if (idProducto == 0)
                        {
                            _logger.LogWarning("Producto no encontrado: {Producto}", venta.Codigo_Producto);
                            continue;
                        }

                        venta.ID_Factura = idFactura;
                        venta.ID_Producto = idProducto;

                        await _repository.InsertSaleAsync(venta);
                        loadedCount++;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al cargar factura {Factura}: {Message}", 
                        facturaGroup.Key, ex.Message);
                }
            }

            _logger.LogInformation("Carga de ventas completada: {Count} registros", loadedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en carga de ventas: {Message}", ex.Message);
            throw;
        }

        return loadedCount;
    }
}
