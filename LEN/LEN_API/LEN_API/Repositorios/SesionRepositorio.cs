using LEN_API.Datos;
using LEN_API.Datos.Entidades;
using Microsoft.EntityFrameworkCore;

namespace LEN_API.Repositorios;

public class SesionRepositorio : ISesionRepositorio
{
    private readonly ContextoLen _contexto;

    public SesionRepositorio(ContextoLen contexto)
    {
        _contexto = contexto;
    }

    public async Task<bool> EstaRevocada(Guid jti)
    {
        return await _contexto.TB_SESION_REVOCADA.AnyAsync(s => s.Jti == jti);
    }

    public async Task Revocar(Guid jti, int idUsuario, DateTime fechaVencimiento)
    {
        // un token vencido ya lo rechaza la firma: su fila no protege nada
        var ahora = DateTime.Now;
        await _contexto.TB_SESION_REVOCADA
            .Where(s => s.FechaVencimiento < ahora)
            .ExecuteDeleteAsync();

        if (await EstaRevocada(jti))
            return;

        _contexto.TB_SESION_REVOCADA.Add(new TB_SESION_REVOCADA
        {
            Jti = jti,
            IdUsuario = idUsuario,
            FechaVencimiento = fechaVencimiento
        });

        await _contexto.SaveChangesAsync();
    }
}
