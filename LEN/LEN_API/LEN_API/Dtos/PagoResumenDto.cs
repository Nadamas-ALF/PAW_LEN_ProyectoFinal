
namespace LEN_API.Dtos;

public class PagoResumenDto
{
    public int TotalPagos { get; set; }

    public decimal TotalRecaudado { get; set; }

    public int PagosHoy { get; set; }

    public decimal RecaudadoHoy { get; set; }

    public int PagosAnulados { get; set; }
}
