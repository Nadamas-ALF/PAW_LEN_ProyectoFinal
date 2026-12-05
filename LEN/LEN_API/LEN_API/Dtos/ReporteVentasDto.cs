namespace LEN_API.Dtos;

// Reporte de ventas por rango. Las tres partes usan las mismas fechas
public class ReporteVentasDto
{
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public ResumenVentasDto Resumen { get; set; } = new();
    public List<VentaPorDiaDto> VentasPorDia { get; set; } = [];
    public List<ProductoVendidoDto> ProductosMasVendidos { get; set; } = [];
}

// SP_Reporte_ResumenVentas
public class ResumenVentasDto
{
    public decimal TotalVentas { get; set; }
    public int CantidadPedidos { get; set; }
    public decimal TicketPromedio { get; set; }
    public int ProductosVendidos { get; set; }
}

// SP_Reporte_VentasPorDia
public class VentaPorDiaDto
{
    public DateTime Fecha { get; set; }
    public int CantidadPedidos { get; set; }
    public decimal TotalVentas { get; set; }
}

// SP_Reporte_ProductosMasVendidos. El tablero lo usa tambien para su top 5
public class ProductoVendidoDto
{
    public int IdProducto { get; set; }
    public string NombreProducto { get; set; } = string.Empty;
    public string NombreCategoria { get; set; } = string.Empty;
    public int UnidadesVendidas { get; set; }
    public decimal TotalVendido { get; set; }
}
