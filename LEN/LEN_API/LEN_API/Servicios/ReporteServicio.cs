using LEN_API.Dtos;
using LEN_API.Repositorios;

namespace LEN_API.Servicios;

public class ReporteServicio : IReporteServicio
{
    private const int CantidadProductos = 10;

    private readonly IReporteRepositorio _repositorio;

    public ReporteServicio(IReporteRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<ReporteVentasDto> ConsultarVentas(DateTime? fechaInicio, DateTime? fechaFin)
    {
        var inicio = fechaInicio?.Date;
        var fin = fechaFin?.Date;

        if (inicio.HasValue)
            RangoAnios.Validar(inicio.Value.Year);
        if (fin.HasValue)
            RangoAnios.Validar(fin.Value.Year);

        // fecha faltante y rango invertido los rechaza el procedimiento con THROW 50000,
        // por eso el resumen va primero
        var resumen = await _repositorio.ResumenVentas(inicio, fin);

        return new ReporteVentasDto
        {
            FechaInicio = inicio!.Value,
            FechaFin = fin!.Value,
            Resumen = resumen,
            VentasPorDia = await _repositorio.VentasPorDia(inicio, fin),
            ProductosMasVendidos = await _repositorio.ProductosMasVendidos(inicio, fin, CantidadProductos)
        };
    }
}
