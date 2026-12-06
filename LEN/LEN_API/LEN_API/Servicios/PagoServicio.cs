
using LEN_API.Dtos;
using LEN_API.Repositorios;

namespace LEN_API.Servicios;

public class PagoServicio : IPagoServicio
{
    private readonly IPagoRepositorio _repositorio;

    public PagoServicio(IPagoRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<List<PagoAdminDto>> Listar(
        string? busqueda,
        int? idEstadoPago,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        int pagina,
        int tamanoPagina)
    {
        return await _repositorio.Listar(
            busqueda,
            idEstadoPago,
            fechaInicio,
            fechaFin,
            pagina,
            tamanoPagina);
    }

    public async Task<PagoResumenDto?> ConsultarResumen()
    {
        return await _repositorio.ConsultarResumen();
    }
}
