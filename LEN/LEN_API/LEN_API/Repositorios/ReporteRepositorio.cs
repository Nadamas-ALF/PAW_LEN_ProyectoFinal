using LEN_API.Datos;
using LEN_API.Dtos;
using Microsoft.EntityFrameworkCore;

namespace LEN_API.Repositorios;

public class ReporteRepositorio : IReporteRepositorio
{
    private readonly ContextoLen _contexto;

    public ReporteRepositorio(ContextoLen contexto)
    {
        _contexto = contexto;
    }

    public async Task<ResumenVentasDto> ResumenVentas(DateTime? fechaInicio, DateTime? fechaFin)
    {
        var filas = await _contexto.Database
            .SqlQuery<ResumenVentasDto>($@"
                EXEC dbo.SP_Reporte_ResumenVentas
                    @FechaInicio = {fechaInicio},
                    @FechaFin = {fechaFin}")
            .ToListAsync();

        return filas.Single();
    }

    public async Task<List<VentaPorDiaDto>> VentasPorDia(DateTime? fechaInicio, DateTime? fechaFin)
    {
        return await _contexto.Database
            .SqlQuery<VentaPorDiaDto>($@"
                EXEC dbo.SP_Reporte_VentasPorDia
                    @FechaInicio = {fechaInicio},
                    @FechaFin = {fechaFin}")
            .ToListAsync();
    }

    public async Task<List<ProductoVendidoDto>> ProductosMasVendidos(DateTime? fechaInicio, DateTime? fechaFin, int cantidad)
    {
        return await _contexto.Database
            .SqlQuery<ProductoVendidoDto>($@"
                EXEC dbo.SP_Reporte_ProductosMasVendidos
                    @FechaInicio = {fechaInicio},
                    @FechaFin = {fechaFin},
                    @Cantidad = {cantidad}")
            .ToListAsync();
    }
}
