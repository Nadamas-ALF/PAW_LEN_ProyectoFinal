
namespace LEN_API.Dtos;

public class CarritoLineaDto
{
    public int IdProducto { get; set; }

    public string NombreProducto { get; set; } = string.Empty;

    public string? RutaImagen { get; set; }

    public decimal PrecioUnitario { get; set; }

    public int Cantidad { get; set; }

    public decimal SubtotalLinea { get; set; }

    public int StockDisponible { get; set; }

    public bool EsPiezaUnica { get; set; }

    public bool Disponible { get; set; }
}
