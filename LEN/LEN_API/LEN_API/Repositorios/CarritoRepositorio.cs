
using LEN_API.Datos;
using LEN_API.Dtos;
using Microsoft.EntityFrameworkCore;

namespace LEN_API.Repositorios;

public class CarritoRepositorio : ICarritoRepositorio
{
    private readonly ContextoLen _contexto;

    public CarritoRepositorio(ContextoLen contexto)
    {
        _contexto = contexto;
    }

    // ------------------------------------------------------------
    // Consultar carrito
    // ------------------------------------------------------------

    public async Task<List<CarritoLineaDto>> Consultar(int idUsuario)
    {
        return await _contexto.Database
            .SqlQuery<CarritoLineaDto>($@"
                EXEC dbo.SP_Carrito_Consultar
                    @IdUsuario = {idUsuario}")
            .ToListAsync();
    }

    // ------------------------------------------------------------
    // Agregar producto
    // ------------------------------------------------------------

    public async Task<int> AgregarProducto(
        int idUsuario,
        int idProducto,
        int cantidad)
    {
        return await EjecutarYObtenerCantidad($@"
            EXEC dbo.SP_Carrito_AgregarProducto
                @IdUsuario = {idUsuario},
                @IdProducto = {idProducto},
                @Cantidad = {cantidad}");
    }

    // ------------------------------------------------------------
    // Actualizar cantidad
    // ------------------------------------------------------------

    public async Task<int> ActualizarCantidad(
        int idUsuario,
        int idProducto,
        int cantidad)
    {
        return await EjecutarYObtenerCantidad($@"
            EXEC dbo.SP_Carrito_ActualizarCantidad
                @IdUsuario = {idUsuario},
                @IdProducto = {idProducto},
                @Cantidad = {cantidad}");
    }

    // ------------------------------------------------------------
    // Eliminar producto
    // ------------------------------------------------------------

    public async Task<int> EliminarProducto(
        int idUsuario,
        int idProducto)
    {
        return await EjecutarYObtenerCantidad($@"
            EXEC dbo.SP_Carrito_EliminarProducto
                @IdUsuario = {idUsuario},
                @IdProducto = {idProducto}");
    }

    private async Task<int> EjecutarYObtenerCantidad(FormattableString sql)
    {
        var resultado = await _contexto.Database
            .SqlQuery<CarritoCantidadDto>(sql)
            .ToListAsync();

        return resultado.FirstOrDefault()?.CantidadItems ?? 0;
    }
}
