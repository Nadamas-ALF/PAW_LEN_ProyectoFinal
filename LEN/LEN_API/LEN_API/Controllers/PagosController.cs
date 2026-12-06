
using LEN_API.Dtos;
using LEN_API.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LEN_API.Controllers;

// BT-12. Administracion de pagos: solo Administrador.
[ApiController]
[Authorize]
[Route("api/pagos")]
public class PagosController : ControllerBase
{
    private readonly IPagoServicio _servicio;

    public PagosController(IPagoServicio servicio)
    {
        _servicio = servicio;
    }

    // HU-PAG-001. Consultar pagos con filtros y paginacion.
    [Authorize(Roles = "Administrador")]
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] int? idEstadoPago,
        [FromQuery] DateTime? fechaInicio,
        [FromQuery] DateTime? fechaFin,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 10)
    {
        return Ok(await _servicio.Listar(
            busqueda,
            idEstadoPago,
            fechaInicio,
            fechaFin,
            pagina,
            tamanoPagina));
    }

    // HU-PAG-001. Consultar indicadores generales de pagos.
    [Authorize(Roles = "Administrador")]
    [HttpGet("resumen")]
    public async Task<IActionResult> ConsultarResumen()
    {
        var resumen = await _servicio.ConsultarResumen();

        if (resumen is null)
        {
            return NotFound(new
            {
                mensaje = "No se encontró el resumen de pagos."
            });
        }

        return Ok(resumen);
    }
}
