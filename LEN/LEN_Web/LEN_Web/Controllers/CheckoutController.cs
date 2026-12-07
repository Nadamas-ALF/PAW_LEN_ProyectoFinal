using System.Text.RegularExpressions;
using LEN_Web.Models;
using LEN_Web.Utilidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LEN_Web.Controllers
{
    // BT-09: Recibe la confirmacion del checkout.
    // La compra se registra exclusivamente mediante LEN_API.
    [Authorize(Roles = "Cliente")]
    public class CheckoutController : Controller
    {
        private readonly IClienteApi _api;

        public CheckoutController(IClienteApi api)
        {
            _api = api;
        }

        // ------------------------------------------------------------
        // HU-PED-003 y HU-PED-004
        // Confirmar compra con pago simulado.
        // ------------------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirmar(
            int idDireccionSeleccionada,
            int idMetodoPagoSeleccionado,
            string? datoPagoSimulado)
        {
            // Verificar los datos obligatorios.
            if (idDireccionSeleccionada <= 0 ||
                idMetodoPagoSeleccionado < 1 ||
                idMetodoPagoSeleccionado > 4)
            {
                TempData["MensajeError"] =
                    "Seleccione una direccion y un metodo de pago validos.";

                return RedirectToAction("Checkout", "Cliente");
            }

            // El comprobante debe contener solo los datos
            // minimos permitidos para la simulacion.
            string? comprobante = datoPagoSimulado?.Trim();

            // Tarjeta: solo se aceptan los ultimos 4 digitos.
            // Nunca enviar numero completo, vencimiento ni CVV.
            if (idMetodoPagoSeleccionado == 1 &&
                (comprobante is null ||
                 !Regex.IsMatch(comprobante, @"^[0-9]{4}$")))
            {
                TempData["MensajeError"] =
                    "El comprobante de tarjeta debe contener " +
                    "unicamente los ultimos cuatro digitos.";

                return RedirectToAction("Checkout", "Cliente");
            }

            // Limitar el tamaño del comprobante.
            if (comprobante is { Length: > 50 })
            {
                TempData["MensajeError"] =
                    "El comprobante de pago no es valido.";

                return RedirectToAction("Checkout", "Cliente");
            }

            // --------------------------------------------------------
            // Enviar la solicitud a LEN_API.
            // El usuario se obtiene del JWT en la API.
            // El costo de envio se calcula nuevamente en la API.
            // --------------------------------------------------------

            var resultado = await _api.Enviar<PedidoConfirmadoRespuesta>(
                HttpMethod.Post,
                "pedidos/confirmar",
                new
                {
                    IdDireccion = idDireccionSeleccionada,
                    IdMetodoPago = idMetodoPagoSeleccionado,
                    DatoPagoSimulado = comprobante
                });

            // Sesion sin permiso.
            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            // Error de validacion o regla de negocio.
            if (resultado.Tipo == TipoResultadoApi.Invalido)
            {
                TempData["MensajeError"] =
                    resultado.MensajeHtml ??
                    "No fue posible confirmar la compra.";

                return RedirectToAction("Checkout", "Cliente");
            }

            // Si la API falla, no afirmar que la compra
            // se registro ni repetir automaticamente el POST.
            if (!resultado.EsExito)
            {
                TempData["MensajeError"] =
                    "No fue posible verificar la confirmacion. " +
                    "Revise sus pedidos antes de intentarlo nuevamente.";

                return RedirectToAction("MisPedidos", "Cliente");
            }

            // Verificar que exista un pedido registrado.
            if (resultado.Datos is null ||
                resultado.Datos.IdPedido <= 0)
            {
                TempData["MensajeError"] =
                    "No se pudo verificar el numero de pedido. " +
                    "Revise su historial antes de volver a comprar.";

                return RedirectToAction("MisPedidos", "Cliente");
            }

            // --------------------------------------------------------
            // Compra confirmada.
            // --------------------------------------------------------

            TempData["MensajeExito"] =
                "Compra simulada confirmada correctamente.";

            // Mostrar el pedido registrado en SQL Server.
            return RedirectToAction(
                "ConfirmacionPedido",
                "Cliente",
                new
                {
                    idPedido = resultado.Datos.IdPedido
                });
        }
    }
}