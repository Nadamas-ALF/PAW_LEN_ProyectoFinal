using LEN_API.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LEN_API.Controllers;

// El [Authorize] sin rol no sobra: con solo el rol no se aplica la politica por
// defecto y una sesion con contrasena temporal pasaria
[ApiController]
[Authorize]
[Authorize(Roles = "Administrador")]
[Route("api/tablero")]
public class TableroController : ControllerBase
{
    private readonly ITableroServicio _servicio;

    public TableroController(ITableroServicio servicio)
    {
        _servicio = servicio;
    }

    // HU-REP-001 y 002. 400 si el anio esta fuera de rango
    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] int? anio)
    {
        return Ok(await _servicio.Consultar(anio));
    }
}
