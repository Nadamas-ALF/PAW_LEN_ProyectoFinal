using LEN_API.Dtos;

namespace LEN_API.Repositorios;

public interface IReporteRepositorio
{
    Task<ResumenVentasDto> ResumenVentas(DateTime? fechaInicio, DateTime? fechaFin);
    Task<List<VentaPorDiaDto>> VentasPorDia(DateTime? fechaInicio, DateTime? fechaFin);
    Task<List<ProductoVendidoDto>> ProductosMasVendidos(DateTime? fechaInicio, DateTime? fechaFin, int cantidad);
}
