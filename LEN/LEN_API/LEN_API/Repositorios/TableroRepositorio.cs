using LEN_API.Datos;
using LEN_API.Dtos;
using Microsoft.EntityFrameworkCore;

namespace LEN_API.Repositorios;

public class TableroRepositorio : ITableroRepositorio
{
    private readonly ContextoLen _contexto;

    public TableroRepositorio(ContextoLen contexto)
    {
        _contexto = contexto;
    }

    // un EXEC no se puede componer en SQL: se trae la lista y se toma la unica fila
    public async Task<ResumenTableroFilaDto> ConsultarResumen()
    {
        var filas = await _contexto.Database
            .SqlQuery<ResumenTableroFilaDto>($@"
                EXEC dbo.SP_Tablero_ConsultarResumen")
            .ToListAsync();

        return filas.Single();
    }

    public async Task<List<ActividadRecienteDto>> ConsultarActividadReciente(int cantidad)
    {
        return await _contexto.Database
            .SqlQuery<ActividadRecienteDto>($@"
                EXEC dbo.SP_Tablero_ConsultarActividadReciente
                    @Cantidad = {cantidad}")
            .ToListAsync();
    }

    public async Task<List<VentaMensualDto>> ConsultarVentasMensuales(int anio)
    {
        return await _contexto.Database
            .SqlQuery<VentaMensualDto>($@"
                EXEC dbo.SP_Tablero_ConsultarVentasMensuales
                    @Anio = {anio}")
            .ToListAsync();
    }

    public async Task<List<PedidosPorEstadoDto>> ConsultarPedidosPorEstado(int anio)
    {
        return await _contexto.Database
            .SqlQuery<PedidosPorEstadoDto>($@"
                EXEC dbo.SP_Tablero_ConsultarPedidosPorEstado
                    @Anio = {anio}")
            .ToListAsync();
    }

    public async Task<List<VentasPorCategoriaDto>> ConsultarVentasPorCategoria(int anio)
    {
        return await _contexto.Database
            .SqlQuery<VentasPorCategoriaDto>($@"
                EXEC dbo.SP_Tablero_ConsultarVentasPorCategoria
                    @Anio = {anio}")
            .ToListAsync();
    }
}
