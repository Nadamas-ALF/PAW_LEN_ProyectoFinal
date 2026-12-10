using LEN_API.Dtos;
using LEN_API.Infraestructura;
using LEN_API.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LEN_API.Controllers;

// Pedidos. El rol se pide en cada accion y no en la clase: BT-10 es del
// Cliente y BT-11 (administracion de pedidos) va a agregar aqui las del
// Administrador.
//
// BT-10: el IdUsuario sale siempre del token, nunca de la URL. Asi un cliente
// solo ve sus pedidos (HU-PED-006 CA-1) y no puede abrir el de otro cambiando
// el numero (HU-PED-007 CA-1 y CA-2)
[ApiController]
[Authorize]
[Route("api/pedidos")]
public class PedidosController : ControllerBase
{
    private readonly IPedidoServicio _servicio;

    public PedidosController(IPedidoServicio servicio)
    {
        _servicio = servicio;
    }

    // HU-PED-006. Cada fila trae TotalFilas para paginar (CA-2)
    [Authorize(Roles = "Cliente")]
    [HttpGet("mios")]
    public async Task<IActionResult> ListarMios(
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 10)
    {
        return Ok(await _servicio.ListarPorUsuario(User.IdUsuario(), pagina, tamanoPagina));
    }

    // HU-PED-007. 404 si no existe o si es de otro usuario: no se dice cual de
    // los dos, para no confirmar que el pedido existe
    [Authorize(Roles = "Cliente")]
    [HttpGet("mios/{idPedido:int}")]
    public async Task<IActionResult> ObtenerMio(int idPedido)
    {
        var pedido = await _servicio.ObtenerDetalle(idPedido, User.IdUsuario());

        if (pedido is null)
        {
            return NotFound(new
            {
                mensaje = "No se encontró el pedido solicitado."
            });
        }

        return Ok(pedido);
    }

    // ------------------------------------------------------------
    // BT-09. Confirmacion de compra
    // HU-PED-001, HU-PED-003 y HU-PED-004
    // ------------------------------------------------------------

    [Authorize(Roles = "Cliente")]
    [HttpPost("confirmar")]
    public async Task<IActionResult> Confirmar(
        [FromBody] ConfirmarPedidoDto datos)
    {
        int idUsuario = User.IdUsuario();

        // La tarifa sale del servidor, nunca del formulario
        var envio = await _servicio.CalcularCostoEnvio(datos.IdDireccion, idUsuario);

        if (!envio.DireccionValida)
        {
            return BadRequest(new
            {
                mensaje = "Seleccione una dirección de envío válida."
            });
        }

        if (envio.Costo is null)
        {
            return StatusCode(503, new
            {
                mensaje = "No hay una tarifa de envío configurada " +
                          "para la dirección seleccionada."
            });
        }

        var resultado = await _servicio.Confirmar(
            idUsuario,
            datos.IdDireccion,
            datos.IdMetodoPago,
            envio.Costo.Value,
            datos.DatoPagoSimulado);

        return Ok(resultado);
    }

    // ------------------------------------------------------------
    // BT-09. Consultar costo de envio.
    // HU-PED-001 y HU-PED-004.
    // ------------------------------------------------------------

    [Authorize(Roles = "Cliente")]
    [HttpGet("costo-envio/{idDireccion:int}")]
    public async Task<IActionResult> ConsultarCostoEnvio(
        int idDireccion)
    {
        var envio = await _servicio.CalcularCostoEnvio(idDireccion, User.IdUsuario());

        if (!envio.DireccionValida)
        {
            return NotFound(new
            {
                mensaje = "No se encontró una dirección válida."
            });
        }

        if (envio.Costo is null)
        {
            return StatusCode(503, new
            {
                mensaje = "No existe una tarifa de envío " +
                          "configurada para esta provincia."
            });
        }

        return Ok(new
        {
            costoEnvio = envio.Costo.Value
        });
    }

    // ------------------------------------------------------------
    // BT-09. HU-PED-005.
    // Consultar confirmacion de compra.
    // ------------------------------------------------------------

    [Authorize(Roles = "Cliente")]
    [HttpGet("confirmacion/{idPedido:int}")]
    public async Task<IActionResult> ConsultarConfirmacion(
        int idPedido)
    {
        // Obtener el usuario autenticado desde el JWT.
        int idUsuario = User.IdUsuario();

        if (idPedido <= 0)
        {
            return NotFound(new
            {
                mensaje = "No fue posible consultar la confirmación."
            });
        }

        // Consultar mediante el servicio existente.
        var confirmacion = await _servicio.ConsultarConfirmacion(
            idPedido,
            idUsuario);

        // No revelar si un pedido de otro cliente existe.
        if (confirmacion == null)
        {
            return NotFound(new
            {
                mensaje = "No fue posible consultar la confirmación."
            });
        }

        return Ok(confirmacion);
    }

    // ------------------------------------------------------------
    // BT-11. Administracion de pedidos: solo Administrador
    // ------------------------------------------------------------

    // HU-ADM-PED-001. Busqueda por cliente, correo o factura (CA-1), estado y
    // rango de fechas (CA-2), paginado con TotalFilas en cada fila (CA-3)
    [Authorize(Roles = "Administrador")]
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] string? busqueda,
        [FromQuery] int? idEstadoPedido,
        [FromQuery] DateTime? fechaInicio,
        [FromQuery] DateTime? fechaFin,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 10)
    {
        return Ok(await _servicio.ListarAdministracion(
            busqueda, idEstadoPedido, fechaInicio, fechaFin, pagina, tamanoPagina));
    }

    // Para el filtro de estado de la bandeja
    [Authorize(Roles = "Administrador")]
    [HttpGet("estados")]
    public async Task<IActionResult> ListarEstados()
    {
        return Ok(await _servicio.ListarEstados());
    }

    // HU-ADM-PED-002. Cualquier pedido, de cualquier cliente (CA-1)
    [Authorize(Roles = "Administrador")]
    [HttpGet("{idPedido:int}")]
    public async Task<IActionResult> ObtenerDetalleAdministracion(int idPedido)
    {
        var pedido = await _servicio.ObtenerDetalleAdministracion(idPedido);

        if (pedido is null)
        {
            return NotFound(new
            {
                mensaje = "El pedido indicado no existe."
            });
        }

        return Ok(pedido);
    }

    // HU-ADM-PED-003 y 004. 400 si la transicion no es valida o falta el motivo
    [Authorize(Roles = "Administrador")]
    [HttpPatch("{idPedido:int}/estado")]
    public async Task<IActionResult> CambiarEstado(int idPedido, [FromBody] CambiarEstadoPedidoDto datos)
    {
        await _servicio.CambiarEstado(User.IdUsuario(), idPedido, datos);

        return Ok(new
        {
            mensaje = datos.IdEstadoNuevo == 4
                ? "El pedido fue cancelado. Se devolvió el stock y el pago y la factura quedaron anulados."
                : "Estado del pedido actualizado correctamente."
        });
    }
}
