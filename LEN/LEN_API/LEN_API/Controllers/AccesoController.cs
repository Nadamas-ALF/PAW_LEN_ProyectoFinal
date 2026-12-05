using LEN_API.Dtos;
using LEN_API.Infraestructura;
using LEN_API.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LEN_API.Controllers;

[ApiController]
[Route("api/acceso")]
public class AccesoController : ControllerBase
{
    private readonly IAccesoServicio _servicio;
    private readonly ISesionServicio _sesiones;

    public AccesoController(IAccesoServicio servicio, ISesionServicio sesiones)
    {
        _servicio = servicio;
        _sesiones = sesiones;
    }

    // HU-ACC-001. 201 con el IdUsuario, o 400 si una regla del procedimiento no se cumple
    [AllowAnonymous]
    [HttpPost("registro")]
    public async Task<IActionResult> Registro([FromBody] RegistroDto datos)
    {
        var idUsuario = await _servicio.Registrar(datos);
        return StatusCode(StatusCodes.Status201Created, new RegistroRespuestaDto { IdUsuario = idUsuario });
    }

    // HU-ACC-002. 200 con la sesion, o 400 con un mensaje que no dice cual de los dos datos fallo
    [AllowAnonymous]
    [HttpPost("iniciar-sesion")]
    public async Task<IActionResult> IniciarSesion([FromBody] IniciarSesionDto datos)
    {
        var sesion = await _servicio.IniciarSesion(datos);

        if (sesion is null)
            return BadRequest(new RespuestaMensajeDto { Mensaje = "El correo o la contraseña no son correctos." });

        return Ok(sesion);
    }

    // HU-ACC-004. 204 siempre y enseguida: exista el correo o no, y salga el envio o no
    // (RQNF-SEC-005). El trabajo lo hace ProcesadorRecuperacion despues de responder
    [AllowAnonymous]
    [HttpPost("recuperacion")]
    public async Task<IActionResult> Recuperacion([FromBody] RecuperacionDto datos)
    {
        await _servicio.Recuperar(datos.Correo);
        return NoContent();
    }

    // HU-ACC-006 y HU-CLI-003. Lo puede llamar una sesion con contrasena temporal pendiente,
    // que es la unica ruta que esa sesion tiene permitida. 200 con la sesion nueva, o 400
    [Authorize(Policy = ManejadorContrasenaTemporal.PoliticaCualquierSesion)]
    [HttpPost("cambiar-contrasena")]
    public async Task<IActionResult> CambiarContrasena([FromBody] CambiarContrasenaDto datos)
    {
        var sesion = await _servicio.CambiarContrasena(User.IdUsuario(), User.SesionConTemporal(), datos);

        // el Web cambia la cookie por la sesion nueva; el token viejo ya no tiene por que servir
        await _sesiones.Revocar(User);
        return Ok(sesion);
    }

    // HU-ACC-003. 204: el token de esta peticion deja de servir aunque no haya vencido (ERR-04).
    // Lo puede llamar tambien una sesion con temporal pendiente
    [Authorize(Policy = ManejadorContrasenaTemporal.PoliticaCualquierSesion)]
    [HttpPost("cerrar-sesion")]
    public async Task<IActionResult> CerrarSesion()
    {
        await _sesiones.Revocar(User);
        return NoContent();
    }

    // Quien es el dueno del token. Sirve para probar que la autenticacion llega al API
    [Authorize(Policy = ManejadorContrasenaTemporal.PoliticaCualquierSesion)]
    [HttpGet("yo")]
    public IActionResult Yo()
    {
        return Ok(new
        {
            IdUsuario = User.FindFirst("IdUsuario")?.Value,
            NombreRol = User.FindFirst("NombreRol")?.Value
        });
    }
}
