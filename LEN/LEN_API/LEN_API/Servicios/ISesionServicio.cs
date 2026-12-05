using System.Security.Claims;

namespace LEN_API.Servicios;

public interface ISesionServicio
{
    // Lo llama la validacion del JWT en cada peticion. Un token sin jti es de antes de
    // la revocacion y tampoco vale: obliga a entrar de nuevo una sola vez
    Task<bool> EstaVigente(ClaimsPrincipal usuario);

    // HU-ACC-003. El token de esta peticion deja de servir aunque no haya vencido (ERR-04)
    Task Revocar(ClaimsPrincipal usuario);
}
