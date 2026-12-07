namespace LEN_API.Dtos;

// BT-09: Resultado de la confirmacion de compra.
public class PedidoConfirmadoDto
{
    public int IdPedido { get; set; }

    public string NumeroFactura { get; set; } = string.Empty;
}