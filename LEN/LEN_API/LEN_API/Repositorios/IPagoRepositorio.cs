
using LEN_API.Dtos;

namespace LEN_API.Repositorios;

public interface IPagoRepositorio
{
    // BT-12. HU-PAG-001. Listar pagos con filtros y paginación.
    Task<List<PagoAdminDto>> Listar(
        string? busqueda,
        int? idEstadoPago,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        int pagina,
        int tamanoPagina);

    // BT-12. HU-PAG-001. Consultar los indicadores generales.
    Task<PagoResumenDto?> ConsultarResumen();
}
