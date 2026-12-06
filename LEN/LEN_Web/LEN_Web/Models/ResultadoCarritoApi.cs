
namespace LEN_Web.Models;

// Respuesta que devuelve la API al modificar el carrito.
public class ResultadoCarritoApi
{
    public string Mensaje { get; set; } = string.Empty;

    public int CantidadItems { get; set; }
}
