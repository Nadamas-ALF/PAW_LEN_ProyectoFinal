namespace LEN_Web.Models
{
    // Reporte de ventas por rango de fechas. Es la respuesta de
    // GET api/reportes/ventas tal cual, mas lo que se escribio en el formulario
    //
    // Cuentan como venta los pedidos Pagado, En preparacion o Entregado. Los
    // cancelados no suman

    public class ResumenReporte
    {
        public decimal TotalVentas { get; set; }

        public int CantidadPedidos { get; set; }

        // Dice si conviene subir precios o vender mas unidades
        public decimal TicketPromedio { get; set; }

        // Suma de unidades, no de lineas
        public int ProductosVendidos { get; set; }
    }

    public class VentaPorDia
    {
        public DateTime Fecha { get; set; }

        public int CantidadPedidos { get; set; }

        public decimal TotalVentas { get; set; }
    }

    public class ProductoVendido
    {
        public int IdProducto { get; set; }

        public string NombreProducto { get; set; } = string.Empty;

        public string NombreCategoria { get; set; } = string.Empty;

        public int UnidadesVendidas { get; set; }

        public decimal TotalVendido { get; set; }
    }

    public class ReporteVentasViewModel
    {
        // Falso cuando las fechas se rechazaron: no hay nada que mostrar
        public bool HayResultado { get; set; }

        // Tal como van en el campo de fecha: aaaa-mm-dd
        public string FechaInicio { get; set; } = string.Empty;

        public string FechaFin { get; set; } = string.Empty;

        public ResumenReporte Resumen { get; set; } = new();

        // Solo los dias con ventas: un dia sin nada no sale como fila en cero
        public List<VentaPorDia> VentasPorDia { get; set; } = new();

        // De mayor a menor por unidades
        public List<ProductoVendido> ProductosMasVendidos { get; set; } = new();
    }
}
