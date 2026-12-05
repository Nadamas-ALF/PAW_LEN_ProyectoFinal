using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LEN_API.Infraestructura;
using LEN_API.Repositorios;

namespace LEN_API.Servicios;

public class SesionServicio : ISesionServicio
{
    private readonly ISesionRepositorio _repositorio;

    public SesionServicio(ISesionRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<bool> EstaVigente(ClaimsPrincipal usuario)
    {
        if (!Guid.TryParse(usuario.FindFirst(JwtRegisteredClaimNames.Jti)?.Value, out var jti))
            return false;

        return !await _repositorio.EstaRevocada(jti);
    }

    public async Task Revocar(ClaimsPrincipal usuario)
    {
        // el token ya paso la validacion, asi que los dos claims estan y son del API
        var jti = Guid.Parse(usuario.FindFirst(JwtRegisteredClaimNames.Jti)!.Value);
        var exp = long.Parse(usuario.FindFirst(JwtRegisteredClaimNames.Exp)!.Value);

        // la base guarda hora local (SYSDATETIME); exp viene en segundos UTC
        var vence = DateTimeOffset.FromUnixTimeSeconds(exp).LocalDateTime;

        await _repositorio.Revocar(jti, usuario.IdUsuario(), vence);
    }
}
