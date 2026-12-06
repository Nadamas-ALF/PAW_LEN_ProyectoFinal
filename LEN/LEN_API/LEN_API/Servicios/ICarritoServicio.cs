
using LEN_API.Dtos;

namespace LEN_API.Servicios;

public interface ICarritoServicio
{
    Task<List<CarritoLineaDto>> Consultar(int idUsuario);

    Task<int> AgregarProducto(
        int idUsuario,
        int idProducto,
        int cantidad);

    Task<int> ActualizarCantidad(
        int idUsuario,
        int idProducto,
        int cantidad);

    Task<int> EliminarProducto(
        int idUsuario,
        int idProducto);
}
