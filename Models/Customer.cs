namespace DataWarehouseETL.Models;

public class Customer
{
    public int ID_Cliente { get; set; }
    public string Codigo_Cliente { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public string? Ciudad { get; set; }
    public string? Pais { get; set; }
    public DateTime Fecha_Registro { get; set; }
    public int ID_Fuente { get; set; }
}
