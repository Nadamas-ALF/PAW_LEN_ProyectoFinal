using Microsoft.AspNetCore.Authorization;
using LEN_Web.Models;
using LEN_Web.Utilidades;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace LEN_Web.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly IWebHostEnvironment _entorno;
        private readonly IClienteApi _api;

        // HU-PUB-001 CA-3. Cuantos productos lleva la seleccion inicial
        private const int ProductosEnPortada = 8;

        public HomeController(IWebHostEnvironment entorno, IClienteApi api)
        {
            _entorno = entorno;
            _api = api;
        }

        // Cuantas tarjetas lleva Comprar por categoria
        private const int CategoriasEnPortada = 4;

        // BT-05. HU-PUB-001. Publica (CA-1). Las dos imagenes de marca son fijas
        // del sitio y siguen saliendo de wwwroot/imagenes
        public async Task<IActionResult> Index()
        {
            ViewData["ImagenMarca"] = DatosEjemplo.Imagen(_entorno, "marca-hero.jpeg");
            ViewData["ImagenHechoAMano"] = DatosEjemplo.Imagen(_entorno, "marca-hecho-a-mano.jpeg");

            var seleccion = await _api.Obtener<List<ProductoResumen>>(
                $"productos/catalogo?pagina=1&tamanoPagina={ProductosEnPortada}");

            if (!seleccion.EsExito || seleccion.Datos is null)
                return this.PaginaError(seleccion);

            foreach (var producto in seleccion.Datos)
                producto.Disponible = producto.Stock > 0;

            // CA-4. Sin destacados, o si esa consulta falla, la seccion no se
            // pinta y el resto de la portada sigue funcionando
            var destacados = await _api.Obtener<List<ProductoDestacado>>("productos/destacados?cantidad=4");

            return View(new PortadaViewModel
            {
                Destacados = destacados.EsExito && destacados.Datos is not null ? destacados.Datos : new(),
                Productos = seleccion.Datos,
                Categorias = await CategoriasParaPortada()
            });
        }

        // Igual que los destacados: si algo falla la seccion no sale y la portada sigue.
        // Una consulta al catalogo por categoria, en paralelo, para sacar su foto y su total
        private async Task<List<CategoriaPortada>> CategoriasParaPortada()
        {
            var activas = await _api.Obtener<List<CategoriaAdmin>>("categorias/activas");

            if (!activas.EsExito || activas.Datos is null)
                return new();

            var consultas = activas.Datos.Select(async categoria =>
            {
                var productos = await _api.Obtener<List<ProductoResumen>>(
                    $"productos/catalogo?idCategoria={categoria.IdCategoria}&pagina=1&tamanoPagina=12");

                if (!productos.EsExito || productos.Datos is null || productos.Datos.Count == 0)
                    return null;

                var conFoto = productos.Datos.FirstOrDefault(p => p.RutaImagen is not null);

                return new CategoriaPortada
                {
                    IdCategoria = categoria.IdCategoria,
                    Nombre = categoria.Nombre,
                    CantidadProductos = productos.Datos[0].TotalFilas,
                    RutaImagen = conFoto?.RutaImagen,
                    TextoAlternativo = conFoto?.TextoAlternativo ?? conFoto?.NombreProducto
                };
            });

            var categorias = await Task.WhenAll(consultas);

            return categorias
                .Where(c => c is not null)
                .Select(c => c!)
                .Take(CategoriasEnPortada)
                .ToList();
        }

        // Lo llama UseStatusCodePagesWithReExecute con el codigo que ya traia la respuesta.
        // 401 no llega aca: la cookie lo convierte en redireccion al inicio de sesion
        [Route("Home/Estado/{codigo:int}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Estado(int codigo)
        {
            return codigo switch
            {
                403 => View("AccesoDenegado"),
                404 => View("NoEncontrado"),
                _ => View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier })
            };
        }

        // Entra por el fallback de Program.cs. Una ruta inexistente no tiene endpoint, y sin
        // endpoint la politica de respaldo manda al visitante anonimo al inicio de sesion
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult NoEncontrado()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NoEncontrado");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
