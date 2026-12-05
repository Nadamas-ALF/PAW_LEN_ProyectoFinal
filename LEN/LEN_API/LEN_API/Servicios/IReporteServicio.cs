using LEN_API.Dtos;

namespace LEN_API.Servicios;

public interface IReporteServicio
{
    // HU-REP-003. Las dos fechas son obligatorias
    Task<ReporteVentasDto> ConsultarVentas(DateTime? fechaInicio, DateTime? fechaFin);
}
