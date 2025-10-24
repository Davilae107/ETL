namespace DataWarehouseETL.Models;

public class Product
{
    public int ID_Producto { get; set; }
    public string Codigo_Producto { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? Categoria { get; set; }
    public string? Subcategoria { get; set; }
    public decimal Precio_Base { get; set; }
    public string? Unidad_Medida { get; set; }
    public int Stock_Disponible { get; set; }
    public DateTime Fecha_Creacion { get; set; }
    public bool Estado { get; set; }
    public int ID_Fuente { get; set; }
}
