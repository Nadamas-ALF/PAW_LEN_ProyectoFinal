
using System.ComponentModel.DataAnnotations;

namespace LEN_API.Dtos;

// Datos enviados por el cliente para modificar su carrito.
public class CarritoProductoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "El producto indicado no es válido.")]
    public int IdProducto { get; set; }

    // La cantidad se valida en el procedimiento almacenado.
    public int Cantidad { get; set; }
}
