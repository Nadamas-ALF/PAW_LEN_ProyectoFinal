using Microsoft.AspNetCore.Authorization;
using LEN_Web.Utilidades;
using Microsoft.AspNetCore.Mvc;
using LEN_Web.Models;
using System.Globalization;


namespace LEN_Web.Controllers
{
    // Pantallas del panel. Solo del rol Administrador
    [Authorize(Roles = "Administrador")]
    public class AdminController : Controller
    {
        private readonly IWebHostEnvironment _entorno;
        private readonly IClienteApi _api;

        public AdminController(IWebHostEnvironment entorno, IClienteApi api)
        {
            _entorno = entorno;
            _api = api;
        }

        // BT-13. HU-REP-001 y HU-REP-002. Sin anio, el actual. Una pestana que no
        // existe abre la primera. El anio fuera de rango lo rechaza el API con 400:
        // se avisa y se vuelve al anio actual en la misma pestana
        public async Task<IActionResult> Tablero(int? anio, string? pestana)
        {
            pestana = TableroViewModel.Pestanas.Contains(pestana) ? pestana : TableroViewModel.Pestanas[0];

            var ruta = anio.HasValue ? $"tablero?anio={anio.Value}" : "tablero";
            var resultado = await _api.Obtener<TableroViewModel>(ruta);

            if (resultado.Tipo == TipoResultadoApi.Invalido)
            {
                TempData["MensajeError"] = resultado.MensajeHtml;
                return RedirectToAction(nameof(Tablero), new { pestana });
            }

            if (resultado.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(resultado);
            if (!resultado.EsExito || resultado.Datos is null) return this.PaginaError(resultado);

            var modelo = resultado.Datos;
            var actual = DateTime.Now.Year;

            modelo.Pestana = pestana!;
            modelo.AniosDisponibles = Enumerable.Range(actual - 4, 5).Reverse().ToList();

            if (!modelo.AniosDisponibles.Contains(modelo.Anio))
            {
                modelo.AniosDisponibles.Add(modelo.Anio);
                modelo.AniosDisponibles.Sort((a, b) => b.CompareTo(a));
            }

            return View(modelo);
        }

        public async Task<IActionResult> Productos(
            string? busqueda,
            int? idCategoria,
            string? mostrar,
            int pagina = 1)
        {
            // Preparar los parametros de consulta
            var parametros = new List<string>
    {
        $"pagina={pagina}",
        $"tamanoPagina={DatosEjemplo.ProductosAdminPorPagina}",
        "soloActivos=false"
    };

            if (!string.IsNullOrWhiteSpace(busqueda))
                parametros.Add($"busqueda={Uri.EscapeDataString(busqueda.Trim())}");

            if (idCategoria.HasValue)
                parametros.Add($"idCategoria={idCategoria.Value}");

            if (mostrar == ListadoProductosViewModel.MostrarUnicas)
                parametros.Add("soloPiezasUnicas=true");
            else if (mostrar == ListadoProductosViewModel.MostrarConStock)
                parametros.Add("soloConStock=true");
            else
                mostrar = null;

            string ruta = "productos?" + string.Join("&", parametros);

            // Consultar productos en la API
            var resultadoProductos =
                await _api.Obtener<List<ProductoAdmin>>(ruta);

            if (resultadoProductos.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoProductos);

            if (!resultadoProductos.EsExito || resultadoProductos.Datos is null)
                return this.PaginaError(resultadoProductos);

            // Consultar categorias para el filtro
            var resultadoCategorias =
                await _api.Obtener<List<CategoriaAdmin>>("categorias");

            if (resultadoCategorias.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoCategorias);

            if (!resultadoCategorias.EsExito || resultadoCategorias.Datos is null)
                return this.PaginaError(resultadoCategorias);

            // Consultar alertas de bajo inventario
            var resultadoAlertas =
                await _api.Obtener<List<AlertaStock>>("productos/bajo-stock");

            if (resultadoAlertas.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoAlertas);

            if (!resultadoAlertas.EsExito || resultadoAlertas.Datos is null)
                return this.PaginaError(resultadoAlertas);

            // Calcular la paginacion
            var productos = resultadoProductos.Datos;
            int totalFilas = productos.FirstOrDefault()?.TotalFilas ?? 0;

            int totalPaginas = Math.Max(
                1,
                (int)Math.Ceiling(
                    totalFilas / (double)DatosEjemplo.ProductosAdminPorPagina));

            // Preparar el modelo de la vista
            var modelo = new ListadoProductosViewModel
            {
                Productos = productos,

                Categorias = resultadoCategorias.Datos
                    .Where(c => c.Activo)
                    .Select(c => new CategoriaOpcion
                    {
                        IdCategoria = c.IdCategoria,
                        Nombre = c.Nombre
                    })
                    .ToList(),

                Busqueda = busqueda,
                IdCategoria = idCategoria,
                Mostrar = mostrar,
                PaginaActual = pagina,
                TotalPaginas = totalPaginas,

                AlertasBajoStock = resultadoAlertas.Datos
            };

            return View(modelo);
        }

        public async Task<IActionResult> ProductoCrear()
        {
            var resultado = await _api.Obtener<List<CategoriaAdmin>>("categorias");

            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            if (!resultado.EsExito || resultado.Datos is null)
                return this.PaginaError(resultado);

            var modelo = new ProductoFormViewModel
            {
                EsEdicion = false,

                Categorias = resultado.Datos
                    .Where(c => c.Activo)
                    .Select(c => new CategoriaOpcion
                    {
                        IdCategoria = c.IdCategoria,
                        Nombre = c.Nombre
                    })
                    .ToList()
            };

            return View(modelo);
        }


        public async Task<IActionResult> ProductoEditar(int idProducto)
        {
            // Consultar los datos reales del producto
            var resultadoProducto = await _api.Obtener<ProductoFormViewModel>(
                $"productos/{idProducto}");

            if (resultadoProducto.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoProducto);

            if (resultadoProducto.Tipo == TipoResultadoApi.NoEncontrado ||
                resultadoProducto.Datos is null)
            {
                TempData["MensajeError"] = "El producto indicado no existe.";
                return RedirectToAction(nameof(Productos));
            }

            if (!resultadoProducto.EsExito)
                return this.PaginaError(resultadoProducto);

            // Consultar las categorías disponibles
            var resultadoCategorias =
                await _api.Obtener<List<CategoriaAdmin>>("categorias");

            if (resultadoCategorias.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoCategorias);

            if (!resultadoCategorias.EsExito || resultadoCategorias.Datos is null)
                return this.PaginaError(resultadoCategorias);

            var formulario = resultadoProducto.Datos;

            formulario.EsEdicion = true;

            formulario.Categorias = resultadoCategorias.Datos
                .Where(c => c.Activo)
                .Select(c => new CategoriaOpcion
                {
                    IdCategoria = c.IdCategoria,
                    Nombre = c.Nombre
                })
                .ToList();

            return View(formulario);
        }


        // BT-05. HU-PRD-007. Las imagenes activas del producto, la principal primero
        public async Task<IActionResult> ProductoImagenes(int idProducto)
        {
            var producto = await _api.Obtener<ProductoFormViewModel>($"productos/{idProducto}");

            if (producto.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(producto);

            if (producto.Tipo == TipoResultadoApi.NoEncontrado)
            {
                TempData["MensajeError"] = "El producto indicado no existe.";
                return RedirectToAction(nameof(Productos));
            }

            if (!producto.EsExito || producto.Datos is null)
                return this.PaginaError(producto);

            var imagenes = await _api.Obtener<List<ImagenProducto>>($"productos/{idProducto}/imagenes");

            if (imagenes.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(imagenes);

            if (!imagenes.EsExito || imagenes.Datos is null)
                return this.PaginaError(imagenes);

            return View(new ImagenesProductoViewModel
            {
                IdProducto = idProducto,
                NombreProducto = producto.Datos.NombreProducto ?? string.Empty,
                Imagenes = imagenes.Datos
            });
        }

        public async Task<IActionResult> Categorias()
        {
            var resultado = await _api.Obtener<List<CategoriaAdmin>>("categorias");

            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            if (!resultado.EsExito || resultado.Datos is null)
                return this.PaginaError(resultado);

            return View(resultado.Datos);
        }

        // BT-11. HU-ADM-PED-001
        private const int PedidosAdminPorPagina = 10;

        public async Task<IActionResult> Pedidos(
            string? busqueda,
            int? idEstado,
            string? fechaInicio,
            string? fechaFin,
            int pagina = 1)
        {
            if (pagina < 1) pagina = 1;

            var estados = await _api.Obtener<List<EstadoPedidoOpcion>>("pedidos/estados");
            if (estados.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(estados);
            if (!estados.EsExito || estados.Datos is null) return this.PaginaError(estados);

            var modelo = new ListadoPedidosAdminViewModel
            {
                Estados = estados.Datos,
                Busqueda = busqueda,
                IdEstado = idEstado,
                FechaInicio = fechaInicio,
                FechaFin = fechaFin,
                PaginaActual = pagina
            };

            // Los filtros viajan por GET para poder compartir la busqueda. Una
            // fecha que no viene en yyyy-MM-dd (la del campo date) se ignora
            var filtros = new List<string> { $"pagina={pagina}", $"tamanoPagina={PedidosAdminPorPagina}" };
            if (!string.IsNullOrWhiteSpace(busqueda)) filtros.Add($"busqueda={Uri.EscapeDataString(busqueda.Trim())}");
            if (idEstado.HasValue) filtros.Add($"idEstadoPedido={idEstado.Value}");
            if (EsFecha(fechaInicio)) filtros.Add($"fechaInicio={fechaInicio}");
            if (EsFecha(fechaFin)) filtros.Add($"fechaFin={fechaFin}");

            var resultado = await _api.Obtener<List<PedidoAdminResumen>>($"pedidos?{string.Join("&", filtros)}");

            // Por ejemplo, la fecha de inicio despues de la de fin: se avisa y la
            // pantalla queda con los filtros para corregirlos
            if (resultado.Tipo == TipoResultadoApi.Invalido)
            {
                TempData["MensajeError"] = resultado.MensajeHtml;
                return View(modelo);
            }

            if (resultado.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(resultado);
            if (!resultado.EsExito || resultado.Datos is null) return this.PaginaError(resultado);

            if (resultado.Datos.Count == 0 && pagina > 1)
                return RedirectToAction(nameof(Pedidos), new { busqueda, idEstado, fechaInicio, fechaFin });

            var totalFilas = resultado.Datos.FirstOrDefault()?.TotalFilas ?? 0;

            modelo.Pedidos = resultado.Datos;
            modelo.TotalPaginas = Math.Max(1, (int)Math.Ceiling(totalFilas / (double)PedidosAdminPorPagina));

            return View(modelo);
        }

        private static bool EsFecha(string? valor) =>
            DateTime.TryParseExact(valor, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out _);

        // BT-11. HU-ADM-PED-002. Aqui no se filtra por usuario: el administrador
        // ve cualquier pedido. Trae tambien los estados a los que se puede pasar
        // (HU-ADM-PED-003) y el historial de cambios (HU-ADM-PED-005)
        public async Task<IActionResult> PedidoDetalle(int idPedido)
        {
            var resultado = await _api.Obtener<DetallePedidoAdminViewModel>($"pedidos/{idPedido}");

            if (resultado.Tipo == TipoResultadoApi.NoEncontrado)
            {
                TempData["MensajeError"] = "No fue posible abrir el pedido solicitado.";
                return RedirectToAction(nameof(Pedidos));
            }

            if (resultado.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(resultado);
            if (!resultado.EsExito || resultado.Datos is null) return this.PaginaError(resultado);

            return View(resultado.Datos);
        }

        // BT-12. HU-PAG-001. Consulta administrativa de pagos.
        private const int PagosAdminPorPagina = 10;

        public async Task<IActionResult> Pagos(
            string? busqueda,
            int? idEstadoPago,
            string? fechaInicio,
            string? fechaFin,
            int pagina = 1)
        {
            if (pagina < 1) pagina = 1;

            var modelo = new ListadoPagosViewModel
            {
                Busqueda = busqueda,
                IdEstadoPago = idEstadoPago,
                FechaInicio = fechaInicio,
                FechaFin = fechaFin,
                PaginaActual = pagina
            };

            var parametros = new List<string>
            {
                $"pagina={pagina}",
                $"tamanoPagina={PagosAdminPorPagina}"
            };

            if (!string.IsNullOrWhiteSpace(busqueda))
                parametros.Add($"busqueda={Uri.EscapeDataString(busqueda.Trim())}");

            if (idEstadoPago.HasValue)
                parametros.Add($"idEstadoPago={idEstadoPago.Value}");

            if (EsFecha(fechaInicio))
                parametros.Add($"fechaInicio={fechaInicio}");

            if (EsFecha(fechaFin))
                parametros.Add($"fechaFin={fechaFin}");

            var resultadoPagos = await _api.Obtener<List<PagoAdmin>>(
                $"pagos?{string.Join("&", parametros)}");

            if (resultadoPagos.Tipo == TipoResultadoApi.Invalido)
            {
                TempData["MensajeError"] = resultadoPagos.MensajeHtml;
                return View(modelo);
            }

            if (resultadoPagos.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoPagos);

            if (!resultadoPagos.EsExito || resultadoPagos.Datos is null)
                return this.PaginaError(resultadoPagos);

            var resultadoResumen =
                await _api.Obtener<PagoResumenAdmin>("pagos/resumen");

            if (resultadoResumen.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoResumen);

            if (!resultadoResumen.EsExito || resultadoResumen.Datos is null)
                return this.PaginaError(resultadoResumen);

            var pagos = resultadoPagos.Datos;
            var resumen = resultadoResumen.Datos;

            int totalFilas = pagos.FirstOrDefault()?.TotalFilas ?? 0;

            modelo.Pagos = pagos;
            modelo.TotalPagos = resumen.TotalPagos;
            modelo.TotalRecaudado = resumen.TotalRecaudado;
            modelo.PagosHoy = resumen.PagosHoy;
            modelo.RecaudadoHoy = resumen.RecaudadoHoy;
            modelo.PagosAnulados = resumen.PagosAnulados;

            modelo.TotalPaginas = Math.Max(
                1,
                (int)Math.Ceiling(totalFilas / (double)PagosAdminPorPagina));

            if (pagos.Count == 0 && pagina > 1)
                return RedirectToAction(nameof(Pagos),
                    new { busqueda, idEstadoPago, fechaInicio, fechaFin });

            return View(modelo);
        }

        public IActionResult Facturas(string? busqueda, string? fechaInicio, string? fechaFin, int pagina = 1)
        {
            return View(DatosEjemplo.Facturas(busqueda, fechaInicio, fechaFin, pagina));
        }

        private const int UsuariosPorPagina = 3;

        public async Task<IActionResult> Usuarios(
            string? busqueda,
            int? idRol,
            bool? activo,
            int pagina = 1)
        {
            // Consultar los usuarios reales del API
            var resultado = await _api.Obtener<List<UsuarioAdmin>>("usuarios");

            if (resultado.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultado);

            if (!resultado.EsExito || resultado.Datos is null)
                return this.PaginaError(resultado);

            var usuarios = resultado.Datos;

            var roles = await _api.Obtener<List<RolOpcion>>("usuarios/roles");

            if (roles.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(roles);

            if (!roles.EsExito || roles.Datos is null)
                return this.PaginaError(roles);

            // Aplicar el filtro de busqueda
            var encontrados = usuarios.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                var texto = busqueda.Trim();

                encontrados = encontrados.Where(usuario =>
                    usuario.NombreCompleto.Contains(texto, StringComparison.OrdinalIgnoreCase)
                    || usuario.Correo.Contains(texto, StringComparison.OrdinalIgnoreCase)
                    || (usuario.Cedula ?? string.Empty).Contains(texto, StringComparison.OrdinalIgnoreCase));
            }

            // Filtrar por rol
            if (idRol.HasValue)
            {
                encontrados = encontrados.Where(usuario =>
                    usuario.IdRol == idRol.Value);
            }

            // Filtrar por estado
            if (activo.HasValue)
            {
                encontrados = encontrados.Where(usuario =>
                    usuario.Activo == activo.Value);
            }

            var lista = encontrados.ToList();

            // Calcular la paginacion
            int totalPaginas = Math.Max(
                1,
                (int)Math.Ceiling(lista.Count / (double)UsuariosPorPagina));

            int paginaSegura = Math.Clamp(pagina, 1, totalPaginas);

            // Preparar el modelo para la vista
            var modelo = new ListadoUsuariosViewModel
            {
                Usuarios = lista
                    .Skip((paginaSegura - 1) * UsuariosPorPagina)
                    .Take(UsuariosPorPagina)
                    .ToList(),

                Roles = roles.Datos,

                Busqueda = busqueda,
                IdRol = idRol,
                Activo = activo,

                PaginaActual = paginaSegura,
                TotalPaginas = totalPaginas,

                // Los indicadores se calculan usando todos los usuarios
                TotalUsuarios = usuarios.Count,
                TotalActivos = usuarios.Count(u => u.Activo),
                TotalInactivos = usuarios.Count(u => !u.Activo),
                TotalAdministradores = usuarios.Count(u => u.EsAdministrador)
            };

            return View(modelo);
        }

        // Es tambien el Perfil del menu de la barra de arriba, con el Id del
        // usuario de la sesion

        public async Task<IActionResult> UsuarioDetalle(int idUsuario)
        {
            // Consultar todos los usuarios para encontrar el solicitado
            var resultadoUsuarios = await _api.Obtener<List<UsuarioAdmin>>("usuarios");

            if (resultadoUsuarios.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoUsuarios);

            if (!resultadoUsuarios.EsExito || resultadoUsuarios.Datos is null)
                return this.PaginaError(resultadoUsuarios);

            var usuarios = resultadoUsuarios.Datos;

            var usuario = usuarios.FirstOrDefault(u => u.IdUsuario == idUsuario);

            if (usuario is null)
            {
                TempData["MensajeError"] = "El usuario indicado no existe.";
                return RedirectToAction(nameof(Usuarios));
            }

            var roles = await _api.Obtener<List<RolOpcion>>("usuarios/roles");

            if (roles.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(roles);

            if (!roles.EsExito || roles.Datos is null)
                return this.PaginaError(roles);

            // Consultar las direcciones activas e inactivas
            var resultadoDirecciones = await _api.Obtener<List<DireccionAdminApi>>(
                $"direcciones/usuarios/{idUsuario}?incluirInactivas=true");

            if (resultadoDirecciones.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoDirecciones);

            if (!resultadoDirecciones.EsExito || resultadoDirecciones.Datos is null)
                return this.PaginaError(resultadoDirecciones);

            // Consultar las provincias para los selectores
            var resultadoProvincias = await _api.Obtener<List<ProvinciaAdminApi>>(
                "direcciones/provincias");

            if (resultadoProvincias.Tipo == TipoResultadoApi.SinPermiso)
                return await this.SinPermiso(resultadoProvincias);

            if (!resultadoProvincias.EsExito || resultadoProvincias.Datos is null)
                return this.PaginaError(resultadoProvincias);

            // Preparar el modelo que utiliza la vista
            var modelo = new DetalleUsuarioViewModel
            {
                Usuario = usuario,
                Roles = roles.Datos,

                Direcciones = resultadoDirecciones.Datos.Select(d => new DireccionEnvio
                {
                    IdDireccion = d.IdDireccion,
                    NombreDestinatario = d.NombreDestinatario,
                    DireccionExacta = d.DireccionExacta,
                    Distrito = d.NombreDistrito,
                    Canton = d.NombreCanton,
                    Provincia = d.NombreProvincia,
                    TelefonoContacto = d.TelefonoContacto,
                    Referencia = d.Referencia,
                    EsPrincipal = d.EsPrincipal,
                    Activo = d.Activo,
                    IdProvincia = d.IdProvincia,
                    IdCanton = d.IdCanton,
                    IdDistrito = d.IdDistrito
                }).ToList(),

                Provincias = resultadoProvincias.Datos.Select(p => new OpcionUbicacion
                {
                    Id = p.IdProvincia,
                    Nombre = p.Nombre
                }).ToList(),

                EsUnicoAdministradorActivo =
                    usuario.EsAdministrador &&
                    usuario.Activo &&
                    usuarios.Count(u => u.EsAdministrador && u.Activo) == 1
            };

            return View(modelo);
        }


        // BT-13. HU-REP-003. Sin fechas, el mes en curso. Si las fechas no sirven, la
        // pantalla se queda con lo escrito y el aviso, sin resultados: no se redirige
        public async Task<IActionResult> Reportes(string? fechaInicio, string? fechaFin)
        {
            if (string.IsNullOrWhiteSpace(fechaInicio) && string.IsNullOrWhiteSpace(fechaFin))
            {
                var hoy = DateTime.Today;
                fechaInicio = new DateTime(hoy.Year, hoy.Month, 1).ToString("yyyy-MM-dd");
                fechaFin = hoy.ToString("yyyy-MM-dd");
            }

            var sinResultado = new ReporteVentasViewModel
            {
                FechaInicio = fechaInicio ?? string.Empty,
                FechaFin = fechaFin ?? string.Empty
            };

            // Una fecha mal escrita no llega al API, que la contestaria en ingles
            if (!EsFechaOVacia(fechaInicio) || !EsFechaOVacia(fechaFin))
            {
                TempData["MensajeError"] = "Una de las fechas no es v&aacute;lida.";
                return View(sinResultado);
            }

            // Falta una fecha, rango invertido y anio fuera de rango los rechaza el API
            var resultado = await _api.Obtener<ReporteVentasViewModel>(
                $"reportes/ventas?fechaInicio={fechaInicio}&fechaFin={fechaFin}");

            if (resultado.Tipo == TipoResultadoApi.Invalido)
            {
                TempData["MensajeError"] = resultado.MensajeHtml;
                return View(sinResultado);
            }

            if (resultado.Tipo == TipoResultadoApi.SinPermiso) return await this.SinPermiso(resultado);
            if (!resultado.EsExito || resultado.Datos is null) return this.PaginaError(resultado);

            // El API devuelve las fechas con hora y el campo de fecha no las entiende asi
            var modelo = resultado.Datos;
            modelo.FechaInicio = sinResultado.FechaInicio;
            modelo.FechaFin = sinResultado.FechaFin;
            modelo.HayResultado = true;

            return View(modelo);
        }

        private static bool EsFechaOVacia(string? fecha) =>
            string.IsNullOrWhiteSpace(fecha) ||
            DateTime.TryParseExact(fecha, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

        public IActionResult FacturaDetalle(int idFactura)
        {
            var factura = DatosEjemplo.DetalleFactura(_entorno, idFactura);

            if (factura is null)
            {
                TempData["MensajeError"] = "No fue posible abrir la factura solicitada.";
                return RedirectToAction(nameof(Facturas));
            }

            return View(factura);
        }


        private class ProvinciaAdminApi
        {
            public int IdProvincia { get; set; }
            public string Nombre { get; set; } = string.Empty;
        }

        private class DireccionAdminApi
        {
            public int IdDireccion { get; set; }
            public int IdUsuario { get; set; }
            public int IdProvincia { get; set; }
            public int IdCanton { get; set; }
            public int IdDistrito { get; set; }

            public string NombreProvincia { get; set; } = string.Empty;
            public string NombreCanton { get; set; } = string.Empty;
            public string NombreDistrito { get; set; } = string.Empty;

            public string NombreDestinatario { get; set; } = string.Empty;
            public string DireccionExacta { get; set; } = string.Empty;
            public string? Referencia { get; set; }
            public string? TelefonoContacto { get; set; }

            public bool EsPrincipal { get; set; }
            public bool Activo { get; set; }
        }

    }
}
