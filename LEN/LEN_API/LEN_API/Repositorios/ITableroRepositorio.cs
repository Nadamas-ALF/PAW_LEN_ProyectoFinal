using LEN_API.Dtos;

namespace LEN_API.Repositorios;

public interface ITableroRepositorio
{
    Task<ResumenTableroFilaDto> ConsultarResumen();
    Task<List<ActividadRecienteDto>> ConsultarActividadReciente(int cantidad);
    Task<List<VentaMensualDto>> ConsultarVentasMensuales(int anio);
    Task<List<PedidosPorEstadoDto>> ConsultarPedidosPorEstado(int anio);
    Task<List<VentasPorCategoriaDto>> ConsultarVentasPorCategoria(int anio);
}
