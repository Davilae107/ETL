using System.Text.RegularExpressions;
using DataWarehouseETL.Models;
using Microsoft.Extensions.Logging;

namespace DataWarehouseETL.Services.Transform;

public class DataTransformationService
{
    private readonly ILogger<DataTransformationService> _logger;
    private static readonly Regex EmailRegex = new Regex(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public DataTransformationService(ILogger<DataTransformationService> logger)
    {
        _logger = logger;
    }

    public List<Customer> TransformCustomers(List<Customer> customers, int idFuente)
    {
        var validCustomers = new List<Customer>();

        foreach (var customer in customers)
        {
            try
            {
                // Validar que campos obligatorios no estén vacíos
                if (string.IsNullOrWhiteSpace(customer.Codigo_Cliente) ||
                    string.IsNullOrWhiteSpace(customer.Nombre) ||
                    string.IsNullOrWhiteSpace(customer.Apellido))
                {
                    _logger.LogWarning("Cliente con datos incompletos ignorado: {Codigo}", customer.Codigo_Cliente);
                    continue;
                }

                // Normalizar texto
                customer.Codigo_Cliente = customer.Codigo_Cliente.Trim().ToUpper();
                customer.Nombre = NormalizeText(customer.Nombre);
                customer.Apellido = NormalizeText(customer.Apellido);
                customer.Email = customer.Email?.Trim().ToLower() ?? string.Empty;
                customer.Telefono = customer.Telefono?.Trim();
                customer.Direccion = NormalizeText(customer.Direccion);
                customer.Ciudad = NormalizeText(customer.Ciudad);
                customer.Pais = NormalizeText(customer.Pais);

                // Validar formato de email
                if (!string.IsNullOrEmpty(customer.Email) && !EmailRegex.IsMatch(customer.Email))
                {
                    _logger.LogWarning("Email inválido para cliente {Codigo}: {Email}", 
                        customer.Codigo_Cliente, customer.Email);
                    customer.Email = string.Empty;
                }

                // Asignar ID de fuente
                customer.ID_Fuente = idFuente;

                // Asignar fecha de registro si no existe
                if (customer.Fecha_Registro == default)
                {
                    customer.Fecha_Registro = DateTime.Now;
                }

                validCustomers.Add(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al transformar cliente {Codigo}: {Message}", 
                    customer.Codigo_Cliente, ex.Message);
            }
        }

        _logger.LogInformation("Transformación de clientes: {Valid} válidos de {Total} totales", 
            validCustomers.Count, customers.Count);

        return validCustomers;
    }

    public List<Product> TransformProducts(List<Product> products, int idFuente)
    {
        var validProducts = new List<Product>();

        foreach (var product in products)
        {
            try
            {
                // Validar que campos obligatorios no estén vacíos
                if (string.IsNullOrWhiteSpace(product.Codigo_Producto) ||
                    string.IsNullOrWhiteSpace(product.Nombre))
                {
                    _logger.LogWarning("Producto con datos incompletos ignorado: {Codigo}", product.Codigo_Producto);
                    continue;
                }

                // Validar precio base
                if (product.Precio_Base < 0)
                {
                    _logger.LogWarning("Producto con precio negativo ignorado: {Codigo}", product.Codigo_Producto);
                    continue;
                }

                // Normalizar texto
                product.Codigo_Producto = product.Codigo_Producto.Trim().ToUpper();
                product.Nombre = NormalizeText(product.Nombre);
                product.Descripcion = product.Descripcion?.Trim();
                product.Categoria = NormalizeText(product.Categoria);
                product.Subcategoria = NormalizeText(product.Subcategoria);
                product.Unidad_Medida = product.Unidad_Medida?.Trim().ToUpper();

                // Validar stock
                if (product.Stock_Disponible < 0)
                {
                    product.Stock_Disponible = 0;
                }

                // Asignar ID de fuente
                product.ID_Fuente = idFuente;

                // Asignar fecha de creación si no existe
                if (product.Fecha_Creacion == default)
                {
                    product.Fecha_Creacion = DateTime.Now;
                }

                // Asignar estado por defecto
                if (product.Estado == default)
                {
                    product.Estado = true;
                }

                validProducts.Add(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al transformar producto {Codigo}: {Message}", 
                    product.Codigo_Producto, ex.Message);
            }
        }

        _logger.LogInformation("Transformación de productos: {Valid} válidos de {Total} totales", 
            validProducts.Count, products.Count);

        return validProducts;
    }

    public List<Sale> TransformSales(List<Sale> sales, int idFuente)
    {
        var validSales = new List<Sale>();

        foreach (var sale in sales)
        {
            try
            {
                // Validar que campos obligatorios no estén vacíos
                if (string.IsNullOrWhiteSpace(sale.Numero_Factura) ||
                    string.IsNullOrWhiteSpace(sale.Codigo_Cliente) ||
                    string.IsNullOrWhiteSpace(sale.Codigo_Producto))
                {
                    _logger.LogWarning("Venta con datos incompletos ignorada");
                    continue;
                }

                // Validar cantidades y precios
                if (sale.Cantidad <= 0 || sale.Precio_Unitario < 0)
                {
                    _logger.LogWarning("Venta con cantidad o precio inválido ignorada: Factura {Factura}", 
                        sale.Numero_Factura);
                    continue;
                }

                // Normalizar
                sale.Numero_Factura = sale.Numero_Factura.Trim().ToUpper();
                sale.Codigo_Cliente = sale.Codigo_Cliente.Trim().ToUpper();
                sale.Codigo_Producto = sale.Codigo_Producto.Trim().ToUpper();

                // Validar descuento
                if (sale.Descuento_Linea < 0)
                {
                    sale.Descuento_Linea = 0;
                }

                // Recalcular total
                sale.Total_Linea = sale.Cantidad * sale.Precio_Unitario - sale.Descuento_Linea;

                // Asignar ID de fuente
                sale.ID_Fuente = idFuente;

                // Asignar fecha si no existe
                if (sale.Fecha_Venta == default)
                {
                    sale.Fecha_Venta = DateTime.Now;
                }

                validSales.Add(sale);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al transformar venta: {Message}", ex.Message);
            }
        }

        _logger.LogInformation("Transformación de ventas: {Valid} válidas de {Total} totales", 
            validSales.Count, sales.Count);

        return validSales;
    }

    private static string NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        // Trim y capitalizar primera letra de cada palabra
        var words = text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i].Length > 0)
            {
                words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1).ToLower();
            }
        }

        return string.Join(" ", words);
    }
}
