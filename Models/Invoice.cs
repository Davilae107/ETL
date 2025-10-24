namespace DataWarehouseETL.Models;

public class Invoice
{
    public int ID_Factura { get; set; }
    public string Numero_Factura { get; set; } = string.Empty;
    public int ID_Cliente { get; set; }
    public DateTime Fecha_Factura { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Impuestos { get; set; }
    public decimal Descuentos { get; set; }
    public decimal Total_General { get; set; }
    public string Estado_Factura { get; set; } = string.Empty;
    public string Metodo_Pago { get; set; } = string.Empty;
    public int ID_Fuente { get; set; }
}
