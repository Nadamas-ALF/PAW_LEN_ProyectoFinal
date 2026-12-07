namespace LEN_API.Dtos;

// BT-09. HU-PED-005.
// Representa una fila del procedimiento
// SP_Pedido_ConsultarConfirmacion.
//
// El procedimiento devuelve una fila por producto,
// repitiendo los datos generales de la compra.

public class ConfirmacionPedidoFilaDto
{
    // Datos del pedido
    public int IdPedido { get; set; }
    public string? NumeroFactura { get; set; }
    public DateTime FechaPedido { get; set; }

    public decimal Subtotal { get; set; }
    public decimal CostoEnvio { get; set; }
    public decimal Total { get; set; }

    // Estado del pedido
    public string NombreEstado { get; set; } = string.Empty;
    public string EstadoVisible { get; set; } = string.Empty;

    // Pago simulado
    public string? NombreMetodoPago { get; set; }
    public string? ComprobantePago { get; set; }

    // Direccion de entrega
    public string NombreDestinatario { get; set; } = string.Empty;
    public string DireccionExacta { get; set; } = string.Empty;
    public string? Referencia { get; set; }

    public string NombreDistrito { get; set; } = string.Empty;
    public string NombreCanton { get; set; } = string.Empty;
    public string NombreProvincia { get; set; } = string.Empty;

    // Producto comprado
    public int IdProducto { get; set; }
    public string NombreProducto { get; set; } = string.Empty;
    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }
    public decimal SubtotalLinea { get; set; }

    public string? RutaImagen { get; set; }
}