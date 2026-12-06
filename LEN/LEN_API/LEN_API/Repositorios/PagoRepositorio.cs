
using LEN_API.Datos;
using LEN_API.Dtos;
using Microsoft.EntityFrameworkCore;

namespace LEN_API.Repositorios;

public class PagoRepositorio : IPagoRepositorio
{
    private readonly ContextoLen _contexto;

    public PagoRepositorio(ContextoLen contexto)
    {
        _contexto = contexto;
    }

    //Listar pagos con filtros y paginación.
    public async Task<List<PagoAdminDto>> Listar(
        string? busqueda,
        int? idEstadoPago,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        int pagina,
        int tamanoPagina)
    {
        return await _contexto.Database
            .SqlQuery<PagoAdminDto>($@"
                EXEC dbo.SP_Pago_Listar
                    @Busqueda = {busqueda},
                    @IdEstadoPago = {idEstadoPago},
                    @FechaInicio = {fechaInicio},
                    @FechaFin = {fechaFin},
                    @Pagina = {pagina},
                    @TamanoPagina = {tamanoPagina}")
            .ToListAsync();
    }

    //Consultar resumen de pagos.
    public async Task<PagoResumenDto?> ConsultarResumen()
    {
        var resultados = await _contexto.Database
            .SqlQuery<PagoResumenDto>($@"
                EXEC dbo.SP_Pago_ConsultarResumen")
            .ToListAsync();

        return resultados.FirstOrDefault();
    }
}
