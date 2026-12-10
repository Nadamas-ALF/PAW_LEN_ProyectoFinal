using System.Text.Json;
using LEN_Web.Models;
using Microsoft.AspNetCore.Authorization;
using LEN_Web.Utilidades;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace LEN_Web.Controllers
{
    // Pantallas del cliente sobre su propia compra y su cuenta. Solo del rol Cliente
    [Authorize(Roles = "Cliente")]
    public class ClienteController : Controller
    {
        private readonly IWebHostEnvironment _entorno;
        private readonly IClienteApi _api;

        public ClienteController(IWebHostEnvironment entorno, IClienteApi api)
        {
            _entorno = entorno;
            _api = api;
        }


        public async Task<IActionResult> Carrito()
        {
            var resultado = await _api.Obtener<List<LineaCarrito>>(
                "carrito/mios");

            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            if (!resultado.EsExito || resultado.Datos is null)
                return this.PaginaError(resultado);

            return View(new CarritoViewModel
            {
                Lineas = resultado.Datos
            });
        }


        public async Task<IActionResult> Checkout()
        {
            // BT-09: Obtener el carrito del cliente autenticado.
            var carrito = await _api.Obtener<List<LineaCarrito>>(
                "carrito/mios");

            if (carrito.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(carrito);

            if (!carrito.EsExito || carrito.Datos is null)
                return this.PaginaError(carrito);

            // No permitir continuar con el carrito vacio.
            if (carrito.Datos.Count == 0)
            {
                TempData["MensajeError"] = "Su carrito está vacío.";
                return RedirectToAction(nameof(Carrito));
            }

            // Comprobar disponibilidad de los productos.
            if (carrito.Datos.Any(linea => !linea.Disponible))
            {
                TempData["MensajeError"] =
                    "Revise la disponibilidad de los productos.";
                return RedirectToAction(nameof(Carrito));
            }

            // HU-PED-001: Consultar las direcciones del cliente.
            var direcciones = await _api.Obtener<List<DireccionEnvio>>(
                "direcciones/mias");

            if (direcciones.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(direcciones);

            if (!direcciones.EsExito || direcciones.Datos is null)
                return this.PaginaError(direcciones);

            // HU-PED-002: Consultar métodos de pago activos.
            var metodosPago = await _api.Obtener<List<MetodoPago>>(
                "metodos-pago");

            if (metodosPago.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(metodosPago);

            if (!metodosPago.EsExito || metodosPago.Datos is null)
                return this.PaginaError(metodosPago);

            var modelo = new CheckoutViewModel
            {
                Lineas = carrito.Datos,

                Direcciones = direcciones.Datos
                    .Where(d => d.Activo)
                    .OrderByDescending(d => d.EsPrincipal)
                    .ToList(),

                // HU-PED-002: Métodos obtenidos desde SQL Server.
                MetodosPago = metodosPago.Datos
            };

            // HU-PED-004: Calcular el costo de envio inicial.
            // Las direcciones ya vienen ordenadas con la principal primero.
            var direccionInicial = modelo.Direcciones.FirstOrDefault();

            if (direccionInicial != null)
            {
                var tarifa = await _api.Obtener<Dictionary<string, decimal>>(
                    $"pedidos/costo-envio/{direccionInicial.IdDireccion}");

                if (tarifa.Tipo == TipoResultadoApi.SinPermiso)
                    return await this.SinPermiso(tarifa);

                if (!tarifa.EsExito || tarifa.Datos is null)
                    return this.PaginaError(tarifa);

                if (!tarifa.Datos.TryGetValue(
                        "costoEnvio", out decimal costoEnvio) ||
                    costoEnvio < 0)
                {
                    TempData["MensajeError"] =
                        "No fue posible calcular el costo de envio.";

                    return RedirectToAction(nameof(Carrito));
                }

                modelo.CostoEnvio = costoEnvio;
            }

            return View(modelo);
        }

        // ------------------------------------------------------------
        // BT-09. Consultar costo de envio al cambiar direccion.
        // ------------------------------------------------------------

        [HttpGet]
        public async Task<IActionResult> ObtenerCostoEnvioCheckout(
            int idDireccion)
        {
            if (idDireccion <= 0)
                return BadRequest(new
                {
                    mensaje = "Seleccione una dirección válida."
                });

            var resultado = await _api
                .Obtener<Dictionary<string, decimal>>(
                    $"pedidos/costo-envio/{idDireccion}");

            if (!resultado.EsExito || resultado.Datos is null)
                return StatusCode(502, new
                {
                    mensaje = "No fue posible consultar el costo de envío."
                });

            if (!resultado.Datos.TryGetValue(
                    "costoEnvio", out decimal costo) ||
                costo < 0)
                return StatusCode(502, new
                {
                    mensaje = "La tarifa de envío no es válida."
                });

            return Json(new
            {
                costoEnvio = costo
            });
        }

        // ------------------------------------------------------------
        // BT-09. HU-PED-005.
        // Consultar confirmacion real de una compra.
        // ------------------------------------------------------------

        public async Task<IActionResult> ConfirmacionPedido(
            int idPedido)
        {
            // Validar el identificador del pedido.
            if (idPedido <= 0)
            {
                TempData["MensajeError"] =
                    "No fue posible consultar la confirmacion.";

                return RedirectToAction(nameof(MisPedidos));
            }

            // Consultar el endpoint de LEN_API.
            // La API identifica al cliente mediante el JWT.
            var resultado = await _api.Obtener<ConfirmacionPedidoViewModel>(
                $"pedidos/confirmacion/{idPedido}");

            // Si el pedido no existe o pertenece a otro usuario,
            // no mostrar informacion de la compra.
            if (resultado.Tipo == TipoResultadoApi.NoEncontrado)
            {
                TempData["MensajeError"] =
                    "No fue posible abrir la confirmacion solicitada.";

                return RedirectToAction(nameof(MisPedidos));
            }

            // Verificar la autorizacion.
            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            // Comprobar que la consulta fue exitosa.
            if (!resultado.EsExito || resultado.Datos is null)
                return this.PaginaError(resultado);

            // Mostrar la confirmacion con informacion real.
            return View(resultado.Datos);
        }

        // BT-10. HU-PED-006. El API solo devuelve los pedidos del usuario del
        // token (CA-1), ya con el estado traducido para el cliente (CA-5)
        private const int PedidosPorPagina = 10;

        public async Task<IActionResult> MisPedidos(int pagina = 1)
        {
            if (pagina < 1) pagina = 1;

            var resultado = await _api.Obtener<List<PedidoResumen>>(
                $"pedidos/mios?pagina={pagina}&tamanoPagina={PedidosPorPagina}");

            if (resultado.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(resultado);
            if (!resultado.EsExito || resultado.Datos is null) return this.PaginaError(resultado);

            // Una pagina que ya no existe vuelve a la primera
            if (resultado.Datos.Count == 0 && pagina > 1)
                return RedirectToAction(nameof(MisPedidos));

            foreach (var pedido in resultado.Datos)
            {
                // un pedido sin factura todavia no tiene numero: se muestra el Id
                if (string.IsNullOrEmpty(pedido.NumeroFactura))
                    pedido.NumeroFactura = $"Pedido #{pedido.IdPedido}";
            }

            // CA-2. Paginado con el TotalFilas que manda el procedimiento
            var totalFilas = resultado.Datos.FirstOrDefault()?.TotalFilas ?? 0;

            return View(new HistorialPedidosViewModel
            {
                Pedidos = resultado.Datos,
                PaginaActual = pagina,
                TotalPaginas = Math.Max(1, (int)Math.Ceiling(totalFilas / (double)PedidosPorPagina))
            });
        }

        // BT-10. HU-PED-007. El procedimiento recibe IdPedido y el IdUsuario del
        // token los dos (CA-1): con solo el IdPedido cualquiera veria el pedido de
        // otro cambiando el numero. Si no es suyo se vuelve al historial con aviso,
        // no se muestra un 404 que ya confirmaria que el pedido existe (CA-2)
        public async Task<IActionResult> PedidoDetalle(int idPedido)
        {
            var resultado = await _api.Obtener<DetallePedidoViewModel>($"pedidos/mios/{idPedido}");

            if (resultado.Tipo == TipoResultadoApi.NoEncontrado)
            {
                TempData["MensajeError"] = "No fue posible abrir el pedido solicitado.";
                return RedirectToAction(nameof(MisPedidos));
            }

            if (resultado.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(resultado);
            if (!resultado.EsExito || resultado.Datos is null) return this.PaginaError(resultado);

            var pedido = resultado.Datos;

            if (string.IsNullOrEmpty(pedido.NumeroFactura))
                pedido.NumeroFactura = $"Pedido #{pedido.IdPedido}";

            // CA-4. TB_ESTADO_PAGO no guarda clase CSS: se elige aca segun el
            // estado. Un pago anulado no se pinta como pagado
            if (string.IsNullOrEmpty(pedido.EstadoPago))
            {
                pedido.EstadoPago = "Sin registrar";
                pedido.NombreMetodoPago = "—";
            }

            pedido.ClaseCssEstadoPago = pedido.EstadoPago switch
            {
                "Pagado" => "LenBadge--Exito",
                "Pendiente" => "LenBadge--Proceso",
                "Anulado" => "LenBadge--Negativo",
                _ => "LenBadge--Neutro"
            };

            return View(pedido);
        }

        // BT-07. Muestra solo los favoritos del usuario de la sesion.
        // La API obtiene IdUsuario del JWT y el SP excluye productos inactivos.
        public async Task<IActionResult> Favoritos()
        {
            var resultado = await _api.Obtener<List<ProductoResumen>>("favoritos/mios");
            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);
            if (!resultado.EsExito || resultado.Datos is null)
                return this.PaginaError(resultado);

            // La tarjeta comparte el mismo modelo del catalogo.
            foreach (var producto in resultado.Datos)
                producto.Disponible = producto.Stock > 0;

            return View(resultado.Datos);
        }

        // BT-02. Solo lectura: datos personales y direcciones activas.
        // Los JSON del API se leen directo a UsuarioCuenta y DireccionEnvio
        public async Task<IActionResult> MiCuenta()
        {
            var cuenta = await _api.Obtener<UsuarioCuenta>("usuarios/yo");
            if (cuenta.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(cuenta);
            if (!cuenta.EsExito || cuenta.Datos is null) return this.PaginaError(cuenta);

            var direcciones = await _api.Obtener<List<DireccionEnvio>>("direcciones/mias");
            if (direcciones.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(direcciones);
            if (!direcciones.EsExito || direcciones.Datos is null) return this.PaginaError(direcciones);

            return View(new CuentaViewModel
            {
                Usuario = cuenta.Datos,
                Direcciones = direcciones.Datos
            });
        }

        // BT-02. Datos, contrasena y direcciones (activas e inactivas). Solo se
        // mandan las 7 provincias: cantones y distritos los pide len.js cuando
        // hace falta (CA-4). Con seccion=direcciones o seccion=datos se muestra solo esa parte
        public async Task<IActionResult> EditarCuenta(string? seccion)
        {
            var cuenta = await _api.Obtener<UsuarioCuenta>("usuarios/yo");
            if (cuenta.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(cuenta);
            if (!cuenta.EsExito || cuenta.Datos is null) return this.PaginaError(cuenta);

            var direcciones = await _api.Obtener<List<DireccionEnvio>>("direcciones/mias?incluirInactivas=true");
            if (direcciones.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(direcciones);
            if (!direcciones.EsExito || direcciones.Datos is null) return this.PaginaError(direcciones);

            // El API manda idProvincia y nombre; OpcionUbicacion usa Id. Se lee como
            // JsonElement para no crear una clase de contrato solo para esto
            var provincias = await _api.Obtener<List<JsonElement>>("direcciones/provincias");
            if (provincias.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(provincias);
            if (!provincias.EsExito || provincias.Datos is null) return this.PaginaError(provincias);

            return View(new EditarCuentaViewModel
            {
                Usuario = cuenta.Datos,
                Direcciones = direcciones.Datos,
                SoloDirecciones = seccion == "direcciones",
                SoloDatos = seccion == "datos",
                Provincias = provincias.Datos.Select(p => new OpcionUbicacion
                {
                    Id = p.GetProperty("idProvincia").GetInt32(),
                    Nombre = p.GetProperty("nombre").GetString() ?? string.Empty
                }).ToList()
            });
        }


        // ------------------------------------------------------------
        // BT-08. Agregar producto al carrito
        // ------------------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarAlCarrito(
            int idProducto,
            int cantidad = 1,
            string? urlRetorno = null)
        {
            if (idProducto < 1)
            {
                TempData["MensajeError"] = "El producto indicado no es válido.";
                return VolverAlOrigen(urlRetorno);
            }
            // Un numero que no cabe en int deja la cantidad en 1 por defecto y se
            // agregaba una unidad sin avisar
            if (!CantidadConvertida(nameof(cantidad)))
            {
                TempData["MensajeError"] = "La cantidad indicada no es válida.";
                return VolverAlOrigen(urlRetorno);
            }


            var resultado = await _api.Enviar<ResultadoCarritoApi>(
                HttpMethod.Post,
                "carrito/productos",
                new { IdProducto = idProducto, Cantidad = cantidad });

            if (resultado.Tipo == TipoResultadoApi.Invalido)
            {
                TempData["MensajeError"] =
                    resultado.MensajeHtml ?? "No fue posible agregar el producto.";
                return VolverAlOrigen(urlRetorno);
            }

            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            if (!resultado.EsExito)
                return this.PaginaError(resultado);

            TempData["MensajeExito"] =
                resultado.Datos?.Mensaje ?? "Producto agregado al carrito.";

            return RedirectToAction(nameof(Carrito));
        }

        // Si la sesion vencio con la pagina abierta, el login devuelve aca por GET:
        // el producto no se agrego y se dice, en vez de un 404
        [HttpGet]
        public IActionResult AgregarAlCarrito()
        {
            TempData["MensajeAviso"] =
                "Tu sesi&oacute;n hab&iacute;a vencido y el producto no se agreg&oacute;. Vuelve a agregarlo desde el cat&aacute;logo.";
            return RedirectToAction(nameof(Carrito));
        }

        private bool CantidadConvertida(string campo) =>
            ModelState.GetFieldValidationState(campo) != ModelValidationState.Invalid;

        private IActionResult VolverAlOrigen(string? urlRetorno)
        {
            if (!string.IsNullOrWhiteSpace(urlRetorno) && Url.IsLocalUrl(urlRetorno))
                return LocalRedirect(urlRetorno);

            return RedirectToAction("Catalogo", "Publico");
        }

        // ------------------------------------------------------------
        // BT-08. Actualizar cantidad
        // ------------------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarCantidadCarrito(
            int idProducto,
            int cantidad)
        {
            if (idProducto < 1)
            {
                TempData["MensajeError"] = "El producto indicado no es válido.";
                return RedirectToAction(nameof(Carrito));
            }
            // Con 0 el procedimiento borra la linea, y aca no hay confirmacion: para
            // quitar esta el boton Eliminar. Tambien cae aca un numero que no cabe en int
            if (!CantidadConvertida(nameof(cantidad)) || cantidad < 1)
            {
                TempData["MensajeError"] =
                    "La cantidad debe ser 1 o más. Para quitar el producto use Eliminar.";
                return RedirectToAction(nameof(Carrito));
            }


            var resultado = await _api.Enviar<ResultadoCarritoApi>(
                HttpMethod.Put,
                "carrito/productos",
                new { IdProducto = idProducto, Cantidad = cantidad });

            if (resultado.Tipo == TipoResultadoApi.Invalido)
            {
                TempData["MensajeError"] =
                    resultado.MensajeHtml ?? "No fue posible actualizar la cantidad.";
                return RedirectToAction(nameof(Carrito));
            }

            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            if (!resultado.EsExito)
                return this.PaginaError(resultado);

            TempData["MensajeExito"] =
                resultado.Datos?.Mensaje ?? "Carrito actualizado correctamente.";

            return RedirectToAction(nameof(Carrito));
        }

        // ------------------------------------------------------------
        // BT-08. Eliminar producto
        // ------------------------------------------------------------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarDelCarrito(int idProducto)
        {
            if (idProducto < 1)
            {
                TempData["MensajeError"] = "El producto indicado no es válido.";
                return RedirectToAction(nameof(Carrito));
            }

            var resultado = await _api.Enviar<ResultadoCarritoApi>(
                HttpMethod.Delete,
                $"carrito/productos/{idProducto}");

            if (resultado.Tipo == TipoResultadoApi.Invalido)
            {
                TempData["MensajeError"] =
                    resultado.MensajeHtml ?? "No fue posible eliminar el producto.";
                return RedirectToAction(nameof(Carrito));
            }

            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            if (!resultado.EsExito)
                return this.PaginaError(resultado);

            TempData["MensajeExito"] =
                resultado.Datos?.Mensaje ?? "Producto eliminado del carrito.";

            return RedirectToAction(nameof(Carrito));
        }

    }
}