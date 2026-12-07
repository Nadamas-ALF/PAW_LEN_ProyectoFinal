using LEN_API.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LEN_API.Controllers;

// BT-09: Catalogo de metodos de pago del cliente.
[ApiController]
[Authorize(Roles = "Cliente")]
[Route("api/metodos-pago")]
public class MetodosPagoController : ControllerBase
{
    private readonly IMetodoPagoServicio _servicio;

    public MetodosPagoController(
        IMetodoPagoServicio servicio)
    {
        _servicio = servicio;
    }

    // HU-PED-002: Consultar metodos disponibles.
    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var metodos = await _servicio.Listar();

        return Ok(metodos);
    }
}