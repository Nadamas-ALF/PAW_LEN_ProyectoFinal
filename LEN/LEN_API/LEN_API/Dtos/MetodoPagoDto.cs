
namespace LEN_API.Dtos;

public class MetodoPagoDto
{
    public int IdMetodoPago { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? EtiquetaDatoPago { get; set; }
}