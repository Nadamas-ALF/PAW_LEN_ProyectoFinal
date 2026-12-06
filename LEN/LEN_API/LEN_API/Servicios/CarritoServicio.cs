
using LEN_API.Dtos;
using LEN_API.Repositorios;

namespace LEN_API.Servicios;

public class CarritoServicio : ICarritoServicio
{
    private readonly ICarritoRepositorio _repositorio;

    public CarritoServicio(ICarritoRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    // ------------------------------------------------------------
    // Consultar carrito
    // ------------------------------------------------------------

    public async Task<List<CarritoLineaDto>> Consultar(int idUsuario)
    {
        return await _repositorio.Consultar(idUsuario);
    }

    // ------------------------------------------------------------
    // Agregar producto
    // ------------------------------------------------------------

    public async Task<int> AgregarProducto(
        int idUsuario,
        int idProducto,
        int cantidad)
    {
        return await _repositorio.AgregarProducto(
            idUsuario,
            idProducto,
            cantidad);
    }

    // ------------------------------------------------------------
    // Actualizar cantidad
    // ------------------------------------------------------------

    public async Task<int> ActualizarCantidad(
        int idUsuario,
        int idProducto,
        int cantidad)
    {
        return await _repositorio.ActualizarCantidad(
            idUsuario,
            idProducto,
            cantidad);
    }

    // ------------------------------------------------------------
    // Eliminar producto
    // ------------------------------------------------------------

    public async Task<int> EliminarProducto(
        int idUsuario,
        int idProducto)
    {
        return await _repositorio.EliminarProducto(
            idUsuario,
            idProducto);
    }
}
