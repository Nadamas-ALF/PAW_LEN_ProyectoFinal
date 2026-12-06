
namespace LEN_API.Dtos;

// BT-12. HU-PAG-001. Representa una fila del listado administrativo de pagos.
public class PagoAdminDto
{
    public int IdPago { get; set; }

    public int IdPedido { get; set; }

    public string? NumeroFactura { get; set; }

    public string NombreCliente { get; set; } = string.Empty;

    public string CorreoCliente { get; set; } = string.Empty;

    public string NombreMetodoPago { get; set; } = string.Empty;

    public decimal Monto { get; set; }

    public DateTime FechaPago { get; set; }

    public string? Comprobante { get; set; }

    public int IdEstadoPago { get; set; }

    public string NombreEstado { get; set; } = string.Empty;

    public int TotalFilas { get; set; }
}
