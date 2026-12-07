using System.ComponentModel.DataAnnotations;

namespace LEN_API.Dtos;

// BT-09: Datos necesarios para confirmar una compra.
// Nunca recibe IdUsuario, costo de envio,
// numero completo de tarjeta, vencimiento ni CVV.
public class ConfirmarPedidoDto
{
    [Range(1, int.MaxValue)]
    public int IdDireccion { get; set; }

    [Range(1, int.MaxValue)]
    public int IdMetodoPago { get; set; }

    [MaxLength(50)]
    public string? DatoPagoSimulado { get; set; }
}