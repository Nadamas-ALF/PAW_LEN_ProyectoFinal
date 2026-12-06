
using LEN_API.Dtos;

namespace LEN_API.Servicios;

public interface IPagoServicio
{
    Task<List<PagoAdminDto>> Listar(
        string? busqueda,
        int? idEstadoPago,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        int pagina,
        int tamanoPagina);

    Task<PagoResumenDto?> ConsultarResumen();
}
