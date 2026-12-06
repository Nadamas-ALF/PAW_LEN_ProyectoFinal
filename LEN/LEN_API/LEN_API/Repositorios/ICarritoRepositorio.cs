
using LEN_API.Dtos;

namespace LEN_API.Repositorios;

public interface ICarritoRepositorio
{
    Task<List<CarritoLineaDto>> Consultar(int idUsuario);

    // Devuelve la cantidad total de unidades en el carrito.
    Task<int> AgregarProducto(int idUsuario, int idProducto, int cantidad);

    // Devuelve la cantidad total de unidades en el carrito.
    Task<int> ActualizarCantidad(int idUsuario, int idProducto, int cantidad);

    // Devuelve la cantidad total de unidades en el carrito.
    Task<int> EliminarProducto(int idUsuario, int idProducto);
}
