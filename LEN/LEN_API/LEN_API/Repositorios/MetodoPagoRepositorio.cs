using LEN_API.Datos;
using LEN_API.Dtos;
using Microsoft.EntityFrameworkCore;

namespace LEN_API.Repositorios;

public class MetodoPagoRepositorio : IMetodoPagoRepositorio
{
    private readonly ContextoLen _contexto;

    public MetodoPagoRepositorio(ContextoLen contexto)
    {
        _contexto = contexto;
    }

    // HU-PED-002: Obtener metodos de pago activos.
    public async Task<List<MetodoPagoDto>> Listar()
    {
        return await _contexto.Database
            .SqlQuery<MetodoPagoDto>(
                $"EXEC dbo.SP_MetodoPago_Listar")
            .ToListAsync();
    }
}