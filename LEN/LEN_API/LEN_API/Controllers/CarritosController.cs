
using LEN_API.Dtos;
using LEN_API.Infraestructura;
using LEN_API.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LEN_API.Controllers;


// El usuario se identifica mediante el JWT
[ApiController]
[Authorize(Roles = "Cliente")]
[Route("api/carrito")]
public class CarritosController : ControllerBase
{
    private readonly ICarritoServicio _servicio;

    public CarritosController(ICarritoServicio servicio)
    {
        _servicio = servicio;
    }

    // ------------------------------------------------------------
    // Consultar carrito
    // ------------------------------------------------------------

    [HttpGet("mios")]
    public async Task<IActionResult> Consultar()
    {
        var carrito = await _servicio.Consultar(User.IdUsuario());

        return Ok(carrito);
    }

    // ------------------------------------------------------------
    // Agregar producto
    // ------------------------------------------------------------

    [HttpPost("productos")]
    public async Task<IActionResult> Agregar(
        [FromBody] CarritoProductoDto datos)
    {
        var cantidadItems = await _servicio.AgregarProducto(
            User.IdUsuario(),
            datos.IdProducto,
            datos.Cantidad);

        return Ok(new
        {
            mensaje = "Producto agregado al carrito correctamente.",
            cantidadItems
        });
    }

    // ------------------------------------------------------------
    // Actualizar cantidad
    // ------------------------------------------------------------

    [HttpPut("productos")]
    public async Task<IActionResult> ActualizarCantidad(
        [FromBody] CarritoProductoDto datos)
    {
        var cantidadItems = await _servicio.ActualizarCantidad(
            User.IdUsuario(),
            datos.IdProducto,
            datos.Cantidad);

        return Ok(new
        {
            mensaje = "Carrito actualizado correctamente.",
            cantidadItems
        });
    }

    // ------------------------------------------------------------
    // Eliminar producto
    // ------------------------------------------------------------

    [HttpDelete("productos/{idProducto:int}")]
    public async Task<IActionResult> Eliminar(int idProducto)
    {
        var cantidadItems = await _servicio.EliminarProducto(
            User.IdUsuario(),
            idProducto);

        return Ok(new
        {
            mensaje = "Producto eliminado del carrito correctamente.",
            cantidadItems
        });
    }
}
