namespace DataWarehouseETL.Models;

public class Sale
{
    public int ID_Venta { get; set; }
    public int ID_Factura { get; set; }
    public int ID_Producto { get; set; }
    public int Cantidad { get; set; }
    public decimal Precio_Unitario { get; set; }
    public decimal Descuento_Linea { get; set; }
    public decimal Total_Linea { get; set; }
    public DateTime Fecha_Venta { get; set; }
    public int ID_Fuente { get; set; }
    
    // Propiedades adicionales para facilitar el ETL
    public string? Numero_Factura { get; set; }
    public string? Codigo_Cliente { get; set; }
    public string? Codigo_Producto { get; set; }
}
