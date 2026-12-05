using LEN_API.Dtos;
using LEN_API.Repositorios;

namespace LEN_API.Servicios;

public class TableroServicio : ITableroServicio
{
    private const int CantidadActividad = 5;
    private const int CantidadTopProductos = 5;

    private readonly ITableroRepositorio _repositorio;
    private readonly IReporteRepositorio _reportes;

    public TableroServicio(ITableroRepositorio repositorio, IReporteRepositorio reportes)
    {
        _repositorio = repositorio;
        _reportes = reportes;
    }

    public async Task<TableroDto> Consultar(int? anio)
    {
        var elegido = anio ?? DateTime.Now.Year;
        RangoAnios.Validar(elegido);

        // una detras de otra: comparten contexto y no admite consultas a la vez
        var fila = await _repositorio.ConsultarResumen();

        return new TableroDto
        {
            Anio = elegido,
            Resumen = fila,
            Comparacion = new ComparacionMensualDto
            {
                VentasMesActual = fila.VentasMesActual,
                VentasMesAnterior = fila.VentasMesAnterior,
                PedidosMesActual = fila.PedidosMesActual,
                PedidosMesAnterior = fila.PedidosMesAnterior,
                ClientesNuevosMesActual = fila.ClientesNuevosMesActual,
                ClientesNuevosMesAnterior = fila.ClientesNuevosMesAnterior
            },
            ActividadReciente = await _repositorio.ConsultarActividadReciente(CantidadActividad),
            VentasMensuales = await _repositorio.ConsultarVentasMensuales(elegido),
            PedidosPorEstado = await _repositorio.ConsultarPedidosPorEstado(elegido),
            ProductosMasVendidos = await _reportes.ProductosMasVendidos(
                new DateTime(elegido, 1, 1), new DateTime(elegido, 12, 31), CantidadTopProductos),
            VentasPorCategoria = await _repositorio.ConsultarVentasPorCategoria(elegido)
        };
    }
}
