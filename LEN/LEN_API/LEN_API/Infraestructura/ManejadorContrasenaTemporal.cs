using Microsoft.AspNetCore.Authorization;

namespace LEN_API.Infraestructura;

// Una sesion con contrasena temporal solo entra a los endpoints marcados con la politica
// CualquierSesion (HU-ACC-006). La politica por defecto ya lo exige, pero un
// [Authorize(Roles = ...)] no la usa: arma su propia politica con el rol y nada mas, y por
// ahi la sesion pasaba (ERR-11). Un manejador sin requisito corre en toda evaluacion, asi
// que cubre tambien los controladores que se agreguen despues
public class ManejadorContrasenaTemporal : IAuthorizationHandler
{
    public const string PoliticaCualquierSesion = "CualquierSesion";

    public Task HandleAsync(AuthorizationHandlerContext contexto)
    {
        if (!contexto.User.SesionConTemporal())
            return Task.CompletedTask;

        var permitida = (contexto.Resource as HttpContext)?.GetEndpoint()?.Metadata
            .GetOrderedMetadata<IAuthorizeData>()
            .Any(a => a.Policy == PoliticaCualquierSesion) == true;

        if (!permitida)
            contexto.Fail();

        return Task.CompletedTask;
    }
}
