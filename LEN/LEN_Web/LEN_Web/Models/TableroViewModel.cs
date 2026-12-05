using System.Globalization;
using LEN_Web.Utilidades;

namespace LEN_Web.Models
{
    // Panel principal del administrador. Es la respuesta de GET api/tablero tal
    // cual, mas lo que la pantalla necesita para dibujar: la pestana abierta, los
    // anios del selector y los graficos ya calculados

    public class ResumenTablero
    {
        // Las ventas no cuentan pedidos cancelados
        public decimal TotalVentas { get; set; }

        public int TotalPedidos { get; set; }

        // Pagados que nadie ha empezado a preparar
        public int PedidosPorPreparar { get; set; }

        public int TotalClientesActivos { get; set; }

        // Activos con stock en cero
        public int TotalProductosAgotados { get; set; }

        public int TotalProductosActivos { get; set; }
    }

    // Lo que va del mes contra el mes anterior completo
    public class ComparacionMensual
    {
        public decimal VentasMesActual { get; set; }
        public decimal VentasMesAnterior { get; set; }
        public int PedidosMesActual { get; set; }
        public int PedidosMesAnterior { get; set; }
        public int ClientesNuevosMesActual { get; set; }
        public int ClientesNuevosMesAnterior { get; set; }
    }

    public class ActividadReciente
    {
        public int IdPedido { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string NombreCliente { get; set; } = string.Empty;

        public decimal Total { get; set; }

        public DateTime Fecha { get; set; }

        // Nombre del estado del pedido
        public string Tipo { get; set; } = string.Empty;

        // Sale de TB_ESTADO_PEDIDO.ClaseCss y pinta el punto
        public string? ClaseCssEstado { get; set; }
    }

    // Vienen los doce meses siempre, con cero donde no hubo nada
    public class VentaMensualTablero
    {
        public int NumeroMes { get; set; }
        public string NombreMes { get; set; } = string.Empty;
        public decimal TotalVentas { get; set; }
        public int CantidadPedidos { get; set; }
        public int CantidadClientes { get; set; }
        public decimal TicketPromedio { get; set; }
    }

    // Vienen los cuatro estados siempre, con cero donde no hubo pedidos
    public class PedidosPorEstado
    {
        public int IdEstadoPedido { get; set; }
        public string NombreEstado { get; set; } = string.Empty;
        public string? ClaseCssEstado { get; set; }
        public int CantidadPedidos { get; set; }
    }

    public class ProductoMasVendido
    {
        public int IdProducto { get; set; }
        public string NombreProducto { get; set; } = string.Empty;
        public string NombreCategoria { get; set; } = string.Empty;
        public int UnidadesVendidas { get; set; }
        public decimal TotalVendido { get; set; }
    }

    public class VentasPorCategoria
    {
        public int IdCategoria { get; set; }
        public string NombreCategoria { get; set; } = string.Empty;
        public int UnidadesVendidas { get; set; }
        public decimal TotalVendido { get; set; }
    }

    // Un pedazo de la dona. Largo y desfase en unidades de una circunferencia
    // de 100, que es como se dibuja el circulo en la vista
    public class SegmentoDona
    {
        public string NombreEstado { get; set; } = string.Empty;
        public string? ClaseCssEstado { get; set; }
        public int Cantidad { get; set; }
        public int PorcentajeEntero { get; set; }
        public string Trazo { get; set; } = string.Empty;
        public string Desfase { get; set; } = string.Empty;
    }

    public enum TendenciaIndicador
    {
        Igual,
        Sube,
        Baja
    }

    public class TableroViewModel
    {
        public static readonly string[] Pestanas = ["ventas", "pedidos", "productos", "clientes"];

        // Del API
        public int Anio { get; set; }
        public ResumenTablero Resumen { get; set; } = new();
        public ComparacionMensual Comparacion { get; set; } = new();
        public List<ActividadReciente> ActividadReciente { get; set; } = new();
        public List<VentaMensualTablero> VentasMensuales { get; set; } = new();
        public List<PedidosPorEstado> PedidosPorEstado { get; set; } = new();
        public List<ProductoMasVendido> ProductosMasVendidos { get; set; } = new();
        public List<VentasPorCategoria> VentasPorCategoria { get; set; } = new();

        // De la pantalla
        public string Pestana { get; set; } = Pestanas[0];
        public List<int> AniosDisponibles { get; set; } = new();

        private static readonly CultureInfo Cultura = new("es-CR");

        public string MesActual => Cultura.DateTimeFormat.GetMonthName(DateTime.Now.Month);

        public string MesAnterior => Cultura.DateTimeFormat.GetMonthName(DateTime.Now.AddMonths(-1).Month);

        public bool HayVentas => VentasMensuales.Any(v => v.TotalVentas > 0);

        public bool HayPedidos => PedidosPorEstado.Any(p => p.CantidadPedidos > 0);

        public bool HayProductos => ProductosMasVendidos.Count > 0 || VentasPorCategoria.Count > 0;

        public bool HayClientes => VentasMensuales.Any(v => v.CantidadClientes > 0);

        public int TotalPedidosAnio => PedidosPorEstado.Sum(p => p.CantidadPedidos);

        // Porcentaje contra el mes anterior. Si el anterior fue cero no hay contra
        // que dividir, y se dice asi en lugar de inventar un "100 %". Que dice lo
        // que se cuenta, para esa frase: "ventas", "clientes nuevos"
        public (TendenciaIndicador Tendencia, string Texto) Comparar(decimal actual, decimal anterior, string que)
        {
            if (anterior <= 0)
                return (TendenciaIndicador.Igual, $"Sin {que} en {MesAnterior} para comparar");

            var cambio = (int)Math.Round((actual - anterior) / anterior * 100, MidpointRounding.AwayFromZero);

            if (cambio > 0)
                return (TendenciaIndicador.Sube, $"{cambio} % m&aacute;s que en {MesAnterior}");

            if (cambio < 0)
                return (TendenciaIndicador.Baja, $"{-cambio} % menos que en {MesAnterior}");

            return (TendenciaIndicador.Igual, $"Igual que en {MesAnterior}");
        }

        public GraficoBarrasViewModel GraficoMensual(
            string descripcion,
            Func<VentaMensualTablero, decimal> valor,
            Func<decimal, string> formato)
        {
            var mayor = VentasMensuales.Count == 0 ? 0 : VentasMensuales.Max(valor);

            return new GraficoBarrasViewModel
            {
                Descripcion = descripcion,
                Barras = VentasMensuales.Select(mes => new BarraGrafico
                {
                    Etiqueta = mes.NombreMes,
                    Valor = formato(valor(mes)),
                    Porcentaje = Grafico.Porcentaje(valor(mes), mayor)
                }).ToList()
            };
        }

        public GraficoBarrasViewModel GraficoTopProductos()
        {
            var mayor = ProductosMasVendidos.Select(p => (decimal)p.UnidadesVendidas).DefaultIfEmpty(0).Max();

            return new GraficoBarrasViewModel
            {
                Descripcion = $"Los {ProductosMasVendidos.Count} productos m&aacute;s vendidos de {Anio}, por unidades",
                Horizontal = true,
                Barras = ProductosMasVendidos.Select(p => new BarraGrafico
                {
                    Etiqueta = p.NombreProducto,
                    Valor = $"{p.UnidadesVendidas} u. &middot; {FormatoMoneda.ColonesSinDecimales(p.TotalVendido)}",
                    Porcentaje = Grafico.Porcentaje(p.UnidadesVendidas, mayor)
                }).ToList()
            };
        }

        public GraficoBarrasViewModel GraficoCategorias()
        {
            var mayor = VentasPorCategoria.Select(c => c.TotalVendido).DefaultIfEmpty(0).Max();

            return new GraficoBarrasViewModel
            {
                Descripcion = $"Ventas por categor&iacute;a en {Anio}",
                Horizontal = true,
                Barras = VentasPorCategoria.Select(c => new BarraGrafico
                {
                    Etiqueta = c.NombreCategoria,
                    Valor = $"{FormatoMoneda.ColonesSinDecimales(c.TotalVendido)} &middot; {c.UnidadesVendidas} u.",
                    Porcentaje = Grafico.Porcentaje(c.TotalVendido, mayor)
                }).ToList()
            };
        }

        // La dona arranca arriba y va en sentido del reloj. Entre pedazo y pedazo
        // queda una ranura del color del fondo, salvo que haya uno solo
        public List<SegmentoDona> SegmentosDona()
        {
            const decimal Ranura = 0.8m;

            var total = TotalPedidosAnio;
            var conPedidos = PedidosPorEstado.Where(p => p.CantidadPedidos > 0).ToList();
            var ranura = conPedidos.Count > 1 ? Ranura : 0m;
            var acumulado = 0m;
            var segmentos = new List<SegmentoDona>();

            foreach (var estado in conPedidos)
            {
                var parte = (decimal)estado.CantidadPedidos / total * 100;
                var largo = Math.Max(parte - ranura, 0.1m);

                segmentos.Add(new SegmentoDona
                {
                    NombreEstado = estado.NombreEstado,
                    ClaseCssEstado = estado.ClaseCssEstado,
                    Cantidad = estado.CantidadPedidos,
                    PorcentajeEntero = (int)Math.Round(parte, MidpointRounding.AwayFromZero),
                    Trazo = $"{Numero(largo)} {Numero(100 - largo)}",
                    Desfase = Numero((125 - acumulado) % 100)
                });

                acumulado += parte;
            }

            return segmentos;
        }

        private static string Numero(decimal valor) =>
            Math.Round(valor, 3).ToString("0.###", CultureInfo.InvariantCulture);
    }
}
