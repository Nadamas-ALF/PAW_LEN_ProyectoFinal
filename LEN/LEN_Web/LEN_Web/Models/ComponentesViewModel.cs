namespace LEN_Web.Models
{
    // Modelos de las parciales compartidas. Son de presentacion: no salen del API
    // ni de la base, los arma la vista que usa la parcial

    public class ResumenImportesViewModel
    {
        public decimal Subtotal { get; set; }

        public decimal CostoEnvio { get; set; }

        public decimal Total => Subtotal + CostoEnvio;

        // En el checkout es Total y en la confirmacion es Total pagado
        public string EtiquetaTotal { get; set; } = "Total";
    }

    public class InsigniaEstadoViewModel
    {
        public string Etiqueta { get; set; } = string.Empty;

        // Sale de TB_ESTADO_PEDIDO.ClaseCss. La vista no elige el color, asi que
        // agregar un estado en la base no obliga a tocar ninguna pantalla
        public string ClaseCss { get; set; } = string.Empty;

        public string? Clases { get; set; }
    }

    public class IndicadorViewModel
    {
        public string Rotulo { get; set; } = string.Empty;

        // Nombre del icono de Bootstrap, sin el prefijo bi-. Sin icono el rotulo
        // va solo, como en los cuatro de Pagos
        public string? Icono { get; set; }

        public string Valor { get; set; } = string.Empty;

        // Opcional: dos de los de Pagos no lo llevan
        public string? Pie { get; set; }

        // Con url el pie se vuelve enlace. Solo el de productos agotados lo usa
        public string? UrlPie { get; set; }

        // El de agotados va en rojo: no es decoracion, avisa que hay que actuar
        public bool Atencion { get; set; }

        // Solo el tablero: lo mismo que Atencion pero en color de advertencia
        public bool Aviso { get; set; }

        // Comparacion con el mes anterior, solo en el tablero. Sin texto no se
        // pinta. El texto lleva la direccion en palabras: el color y la flecha
        // la repiten, no la reemplazan
        public string? TextoTendencia { get; set; }

        public TendenciaIndicador Tendencia { get; set; }
    }

    public class BarraGrafico
    {
        // Se escapa al pintarse: puede traer el nombre de un producto
        public string Etiqueta { get; set; } = string.Empty;

        // Texto ya formateado, se pinta con Html.Raw. Nada que venga del usuario
        public string Valor { get; set; } = string.Empty;

        // En pasos de 5, sale de Grafico.Porcentaje
        public int Porcentaje { get; set; }
    }

    // Barras del tablero: verticales por mes, horizontales para un top
    public class GraficoBarrasViewModel
    {
        // Va al lector de pantalla como titulo de la tabla oculta. Con Html.Raw
        public string Descripcion { get; set; } = string.Empty;

        public bool Horizontal { get; set; }

        public List<BarraGrafico> Barras { get; set; } = new();
    }

    public class AccionEncabezado
    {
        public string Texto { get; set; } = string.Empty;

        public string? Icono { get; set; }

        // Una de las dos: con Url sale un enlace, con ModalObjetivo un boton que
        // abre la modal. Las 14 pantallas de admin usan solo esas dos formas
        public string? Url { get; set; }

        public string? ModalObjetivo { get; set; }

        public string Clase { get; set; } = "LenBoton LenBoton--Secundario";
    }

    public class EncabezadoViewModel
    {
        // Solo el Tablero lo lleva
        public string? Subtitulo { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string? Texto { get; set; }

        public List<AccionEncabezado> Acciones { get; set; } = new();
    }

    public class MigaViewModel
    {
        public string Texto { get; set; } = string.Empty;

        // La ultima miga no lleva url: es la pagina abierta
        public string? Url { get; set; }
    }

    public class FilaDato
    {
        public string Etiqueta { get; set; } = string.Empty;

        // Vacio se pinta como raya: un dd en blanco se lee como un error de la
        // pagina, no como un dato que el usuario no lleno
        public string? Valor { get; set; }
    }

    public class DatosViewModel
    {
        public List<FilaDato> Filas { get; set; } = new();

        public string? Clases { get; set; }
    }

    // La tarjeta de una direccion. Sale en Cliente/EditarCuenta y en
    // Admin/UsuarioDetalle, que la plantilla ya pedia compartir (RG-113)
    // Lo que cambia entre las dos son la ruta del POST, el IdUsuario que solo
    // manda el panel, y si la modal de editar es una por fila o una compartida
    public class TarjetaDireccionViewModel
    {
        public DireccionEnvio Direccion { get; set; } = new();

        public string RutaDesactivar { get; set; } = string.Empty;

        // BT-02. Si viene vacia no se pinta el boton de marcar como principal.
        // Cliente/EditarCuenta la pasa; Admin/UsuarioDetalle todavia no
        public string RutaMarcarPrincipal { get; set; } = string.Empty;

        // Solo el panel lo manda: el cliente actua sobre sus propias direcciones
        // y el IdUsuario sale del token de la sesion
        public int? IdUsuario { get; set; }

        // El objetivo del boton de editar, con la almohadilla incluida
        public string ModalEditar { get; set; } = string.Empty;

        // El panel distingue Activa de Inactiva. El cliente solo marca la de baja
        public bool MostrarInsigniaActiva { get; set; }

        // Los data- que len.js copia a la modal compartida. Vacio cuando hay una
        // modal por direccion y no hace falta
        public Dictionary<string, string?> Datos { get; set; } = new();

        // Las dos pantallas pintan el boton de desactivar distinto: el cliente
        // en secundario y el panel en rojo. Los valores por omision son los del
        // cliente. Unificarlo seria rediseniar, y eso no toca en esta fase
        public string ClaseBotonDesactivar { get; set; } = "LenBoton LenBoton--Secundario LenBoton--Pequeno";

        public string ClaseFormulario { get; set; } = "d-inline";
    }

    public class SelectoresUbicacionViewModel
    {
        // Los identificadores se arman con Prefijo mas el campo mas Sufijo, igual
        // que en la plantilla: AgregarProvincia y EditarProvincia1
        public string Prefijo { get; set; } = string.Empty;

        public string Sufijo { get; set; } = string.Empty;

        public List<OpcionUbicacion> Provincias { get; set; } = new();

        // Vacios cuando todavia no hay provincia elegida. Entonces los dos
        // selectores de abajo nacen deshabilitados
        public List<OpcionUbicacion> Cantones { get; set; } = new();

        public List<OpcionUbicacion> Distritos { get; set; } = new();

        public int? IdProvincia { get; set; }

        public int? IdCanton { get; set; }

        public int? IdDistrito { get; set; }
    }

    public class ConfirmarModalViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string Titulo { get; set; } = string.Empty;

        public string Cuerpo { get; set; } = string.Empty;

        public string TextoConfirmar { get; set; } = "Confirmar";

        // Para que el JavaScript enganche el boton de confirmar
        public string IdBotonConfirmar { get; set; } = string.Empty;
    }

    public enum VarianteAviso
    {
        Exito,
        Aviso,
        Error,
        Info,
    }

    public class AvisoViewModel
    {
        // Titulo y Cuerpo se pintan con Html.Raw porque el texto de la interfaz
        // lleva las tildes como entidades, igual que en las vistas. Un mensaje que
        // venga del API hay que escaparlo antes de pasarlo aqui
        public string Titulo { get; set; } = string.Empty;

        public string? Cuerpo { get; set; }

        public VarianteAviso Variante { get; set; } = VarianteAviso.Info;

        // Nace oculto y lo muestra el JavaScript con la respuesta del API
        public bool Oculto { get; set; }

        // Agrega la X de Bootstrap para descartarlo
        public bool Cerrable { get; set; }

        public string? Clases { get; set; }
    }

    public class VacioViewModel
    {
        public string Titulo { get; set; } = string.Empty;

        public string Texto { get; set; } = string.Empty;

        // El boton es opcional: hacen falta los dos para que se pinte
        public string? TextoBoton { get; set; }

        public string? UrlBoton { get; set; }

        public string? Clases { get; set; }
    }

    public class PaginacionViewModel
    {
        public int PaginaActual { get; set; } = 1;

        public int TotalPaginas { get; set; } = 1;

        // La ruta sin query, por ejemplo /Publico/Catalogo
        public string Ruta { get; set; } = string.Empty;

        // Los filtros de la pantalla. Cada enlace de pagina los arrastra: sin esto
        // se pierde la busqueda al cambiar de pagina
        public Dictionary<string, string?> Filtros { get; set; } = new();

        public string UrlDe(int pagina)
        {
            var partes = Filtros
                .Where(filtro => !string.IsNullOrWhiteSpace(filtro.Value))
                .Select(filtro => $"{Uri.EscapeDataString(filtro.Key)}={Uri.EscapeDataString(filtro.Value!)}")
                .ToList();

            partes.Add($"pagina={pagina}");

            return $"{Ruta}?{string.Join("&", partes)}";
        }

        // Con muchas paginas no se pintan todas: se recorta una ventana alrededor
        // de la actual. El original pintaba un enlace por pagina y con 100 paginas
        // eso es inusable
        public IEnumerable<int> PaginasVisibles(int maximo = 7)
        {
            if (TotalPaginas <= maximo)
            {
                return Enumerable.Range(1, TotalPaginas);
            }

            var inicio = Math.Max(1, PaginaActual - maximo / 2);
            inicio = Math.Min(inicio, TotalPaginas - maximo + 1);

            return Enumerable.Range(inicio, maximo);
        }
    }

    public enum VarianteTarjeta
    {
        // Agregar al carrito y Ver. El titulo va en h3 porque la seccion ya trae h2
        Portada,

        // Corazon de favorito arriba y sin bloque de acciones
        Catalogo,

        // Quitar de favoritos
        Favoritos,
    }

    public class TarjetaProductoViewModel
    {
        public int IdProducto { get; set; }

        public string NombreProducto { get; set; } = string.Empty;

        public string NombreCategoria { get; set; } = string.Empty;

        public decimal Precio { get; set; }

        public string? RutaImagen { get; set; }

        // BT-05. HU-PRD-010. Sin texto, la tarjeta usa el nombre del producto
        public string? TextoAlternativo { get; set; }

        public bool Disponible { get; set; }

        public bool EsFavorito { get; set; }

        public VarianteTarjeta Variante { get; set; }

        // La direccion a la que vuelve el formulario de favoritos, para no perder
        // los filtros de busqueda del catalogo
        public string? UrlRetorno { get; set; }

        public int NivelTitulo { get; set; } = 3;

        public static TarjetaProductoViewModel Desde(
            ProductoResumen producto,
            VarianteTarjeta variante,
            int nivelTitulo = 3,
            bool esFavorito = false,
            string? urlRetorno = null) => new()
            {
                IdProducto = producto.IdProducto,
                NombreProducto = producto.NombreProducto,
                NombreCategoria = producto.NombreCategoria,
                Precio = producto.Precio,
                RutaImagen = producto.RutaImagen,
                TextoAlternativo = producto.TextoAlternativo,
                Disponible = producto.Disponible,
                Variante = variante,
                NivelTitulo = nivelTitulo,
                EsFavorito = esFavorito,
                UrlRetorno = urlRetorno,
            };
    }
}
