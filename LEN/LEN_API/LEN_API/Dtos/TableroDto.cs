namespace LEN_API.Dtos;

// Todo el tablero en una sola respuesta. El resumen, la comparacion y la
// actividad son de hoy; las series son del anio pedido
public class TableroDto
{
    public int Anio { get; set; }
    public ResumenTableroDto Resumen { get; set; } = new();
    public ComparacionMensualDto Comparacion { get; set; } = new();
    public List<ActividadRecienteDto> ActividadReciente { get; set; } = [];
    public List<VentaMensualDto> VentasMensuales { get; set; } = [];
    public List<PedidosPorEstadoDto> PedidosPorEstado { get; set; } = [];
    public List<ProductoVendidoDto> ProductosMasVendidos { get; set; } = [];
    public List<VentasPorCategoriaDto> VentasPorCategoria { get; set; } = [];
}

// SP_Tablero_ConsultarResumen
public class ResumenTableroDto
{
    public decimal TotalVentas { get; set; }
    public int TotalPedidos { get; set; }
    public int PedidosPorPreparar { get; set; }
    public int TotalClientesActivos { get; set; }
    public int TotalProductosAgotados { get; set; }
    public int TotalProductosActivos { get; set; }
}

// La fila completa de SP_Tablero_ConsultarResumen. El servicio la parte en
// resumen y comparacion; al serializar el resumen solo salen sus propiedades
public class ResumenTableroFilaDto : ResumenTableroDto
{
    public decimal VentasMesActual { get; set; }
    public decimal VentasMesAnterior { get; set; }
    public int PedidosMesActual { get; set; }
    public int PedidosMesAnterior { get; set; }
    public int ClientesNuevosMesActual { get; set; }
    public int ClientesNuevosMesAnterior { get; set; }
}

// Mes en curso contra el anterior, sale de la misma fila que el resumen
public class ComparacionMensualDto
{
    public decimal VentasMesActual { get; set; }
    public decimal VentasMesAnterior { get; set; }
    public int PedidosMesActual { get; set; }
    public int PedidosMesAnterior { get; set; }
    public int ClientesNuevosMesActual { get; set; }
    public int ClientesNuevosMesAnterior { get; set; }
}

// SP_Tablero_ConsultarActividadReciente
public class ActividadRecienteDto
{
    public int IdPedido { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string NombreCliente { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string? ClaseCssEstado { get; set; }
}

// SP_Tablero_ConsultarVentasMensuales
public class VentaMensualDto
{
    public int NumeroMes { get; set; }
    public string NombreMes { get; set; } = string.Empty;
    public decimal TotalVentas { get; set; }
    public int CantidadPedidos { get; set; }

    // clientes registrados en el mes
    public int CantidadClientes { get; set; }

    // no viene del procedimiento, sale del total y los pedidos
    public decimal TicketPromedio => CantidadPedidos == 0
        ? 0m
        : Math.Round(TotalVentas / CantidadPedidos, 2);
}

// SP_Tablero_ConsultarPedidosPorEstado
public class PedidosPorEstadoDto
{
    public int IdEstadoPedido { get; set; }
    public string NombreEstado { get; set; } = string.Empty;
    public string? ClaseCssEstado { get; set; }
    public int CantidadPedidos { get; set; }
}

// SP_Tablero_ConsultarVentasPorCategoria
public class VentasPorCategoriaDto
{
    public int IdCategoria { get; set; }
    public string NombreCategoria { get; set; } = string.Empty;
    public int UnidadesVendidas { get; set; }
    public decimal TotalVendido { get; set; }
}
