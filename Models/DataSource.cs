namespace DataWarehouseETL.Models;

public class DataSource
{
    public int ID_Fuente { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public string URL_Conexion { get; set; } = string.Empty;
    public DateTime Fecha_Creacion { get; set; }
    public bool Estado { get; set; }
}
