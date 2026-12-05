using LEN_API.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LEN_API.Controllers;

// Los dos [Authorize] van a proposito, igual que en el tablero
[ApiController]
[Authorize]
[Authorize(Roles = "Administrador")]
[Route("api/reportes")]
public class ReportesController : ControllerBase
{
    private readonly IReporteServicio _servicio;

    public ReportesController(IReporteServicio servicio)
    {
        _servicio = servicio;
    }

    // HU-REP-003. 400 si falta una fecha o el rango esta invertido
    [HttpGet("ventas")]
    public async Task<IActionResult> ConsultarVentas(
        [FromQuery] DateTime? fechaInicio,
        [FromQuery] DateTime? fechaFin)
    {
        return Ok(await _servicio.ConsultarVentas(fechaInicio, fechaFin));
    }
}
