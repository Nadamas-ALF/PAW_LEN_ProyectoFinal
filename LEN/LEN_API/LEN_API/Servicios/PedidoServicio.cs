using System.Globalization;
using LEN_API.Dtos;
using LEN_API.Infraestructura;
using LEN_API.Repositorios;
using System.Text.RegularExpressions;

namespace LEN_API.Servicios;

public class PedidoServicio : IPedidoServicio
{
    private readonly IPedidoRepositorio _repositorio;
    private readonly IDireccionServicio _direcciones;
    private readonly IConfiguration _configuracion;
    private readonly ColaCorreo _colaCorreo;
    private readonly PlantillasCorreo _plantillas;
    private readonly IRegistroErrores _registroErrores;

    public PedidoServicio(
        IPedidoRepositorio repositorio,
        IDireccionServicio direcciones,
        IConfiguration configuracion,
        ColaCorreo colaCorreo,
        PlantillasCorreo plantillas,
        IRegistroErrores registroErrores)
    {
        _repositorio = repositorio;
        _direcciones = direcciones;
        _configuracion = configuracion;
        _colaCorreo = colaCorreo;
        _plantillas = plantillas;
        _registroErrores = registroErrores;
    }

    // ------------------------------------------------------------
    // BT-09. Costo de envio de una direccion del cliente
    // ------------------------------------------------------------

    public async Task<(bool DireccionValida, decimal? Costo)> CalcularCostoEnvio(
        int idDireccion,
        int idUsuario)
    {
        var direccion = await _direcciones.ObtenerPorId(idDireccion, idUsuario);

        if (direccion is null || !direccion.Activo || direccion.IdUsuario != idUsuario)
            return (false, null);

        string? tarifaTexto = _configuracion[
            $"Envio:TarifasPorProvincia:{direccion.IdProvincia}"];

        if (!decimal.TryParse(tarifaTexto, NumberStyles.Number,
                CultureInfo.InvariantCulture, out decimal tarifa) || tarifa < 0)
            return (true, null);

        return (true, tarifa);
    }

    public async Task<List<PedidoResumenDto>> ListarPorUsuario(int idUsuario, int pagina, int tamanoPagina)
    {
        // el procedimiento corrige pagina y tamano invalidos; aca solo se pone techo
        return await _repositorio.ListarPorUsuario(idUsuario, pagina, Math.Clamp(tamanoPagina, 1, 50));
    }

    public async Task<PedidoDetalleDto?> ObtenerDetalle(int idPedido, int idUsuario)
    {
        var filas = await _repositorio.ObtenerDetalle(idPedido, idUsuario);

        if (filas.Count == 0)
            return null;

        var detalle = new PedidoDetalleDto();
        Armar(detalle, filas);
        return detalle;
    }

    // Los dos detalles (cliente y panel) devuelven una fila por producto con
    // el pedido repetido. Aca se toma el pedido de la primera fila y las lineas
    // de todas. Las filas del panel heredan de las del cliente, por eso sirve
    // para los dos
    private static void Armar(PedidoDetalleDto destino, IReadOnlyList<PedidoDetalleFilaDto> filas)
    {
        var p = filas[0];

        destino.IdPedido = p.IdPedido;
        destino.NumeroFactura = p.NumeroFactura;
        destino.FechaPedido = p.FechaPedido;
        destino.Subtotal = p.Subtotal;
        destino.CostoEnvio = p.CostoEnvio;
        destino.Total = p.Total;
        destino.IdEstadoPedido = p.IdEstadoPedido;
        destino.NombreEstado = p.NombreEstado;
        destino.ClaseCssEstado = p.ClaseCssEstado;
        destino.EstadoVisible = p.EstadoVisible;
        destino.MotivoCancelacion = p.MotivoCancelacion;
        destino.EstadoPago = p.EstadoPago;
        destino.FechaPago = p.FechaPago;
        destino.NombreMetodoPago = p.NombreMetodoPago;
        destino.ComprobantePago = p.ComprobantePago;
        destino.Direccion = new DireccionAdminDto
        {
            NombreDestinatario = p.NombreDestinatario,
            TelefonoContacto = p.TelefonoContacto,
            DireccionExacta = p.DireccionExacta,
            Referencia = p.Referencia,
            NombreDistrito = p.NombreDistrito,
            NombreCanton = p.NombreCanton,
            NombreProvincia = p.NombreProvincia
        };
        destino.Lineas = filas.Select(f => new LineaPedidoDto
        {
            IdProducto = f.IdProducto,
            NombreProducto = f.NombreProducto,
            RutaImagen = f.RutaImagen,
            Cantidad = f.Cantidad,
            PrecioUnitario = f.PrecioUnitario,
            SubtotalLinea = f.SubtotalLinea
        }).ToList();
    }

    // ------------------------------------------------------------
    // BT-09. Confirmacion de compra
    // HU-PED-003 y HU-PED-004
    // ------------------------------------------------------------

    public async Task<PedidoConfirmadoDto> Confirmar(
        int idUsuario,
        int idDireccion,
        int idMetodoPago,
        decimal costoEnvioCalculado,
        string? datoPagoSimulado)
    {
        // Validaciones generales.
        if (idUsuario <= 0)
            throw new ExcepcionNegocio(
                "El usuario no es válido.");

        if (idDireccion <= 0)
            throw new ExcepcionNegocio(
                "Seleccione una dirección válida.");

        if (costoEnvioCalculado < 0)
            throw new ExcepcionNegocio(
                "El costo de envío no es válido.");

        string comprobante =
            (datoPagoSimulado ?? string.Empty).Trim();

        // Validar el comprobante segun el metodo seleccionado.
        // IDs sujetos a verificacion del catalogo SQL.
        switch (idMetodoPago)
        {
            case 1: // Tarjeta

                // Nunca aceptar el numero completo.
                if (!Regex.IsMatch(comprobante, @"^\d{4}$"))
                    throw new ExcepcionNegocio(
                        "El comprobante de tarjeta debe " +
                        "contener solo los últimos cuatro dígitos.");

                break;

            case 2: // Transferencia bancaria

                if (string.IsNullOrWhiteSpace(comprobante) ||
                    comprobante.Length > 50 ||
                    comprobante.Any(char.IsControl))
                    throw new ExcepcionNegocio(
                        "Ingrese una referencia de transferencia válida.");

                break;

            case 3: // SINPE Movil

                // Aceptar telefono con o sin guion.
                var telefono = comprobante
                    .Replace("-", "")
                    .Replace(" ", "");

                if (!Regex.IsMatch(telefono, @"^\d{8}$"))
                    throw new ExcepcionNegocio(
                        "El teléfono SINPE debe tener ocho dígitos.");

                comprobante = telefono;
                break;

            case 4: // Efectivo contra entrega

                // No se solicita comprobante al cliente.
                if (!string.IsNullOrEmpty(comprobante))
                    throw new ExcepcionNegocio(
                        "El pago en efectivo no requiere comprobante.");

                break;

            default:
                throw new ExcepcionNegocio(
                    "Seleccione un método de pago válido.");
        }

        // Ejecutar el procedimiento almacenado
        // mediante el repositorio existente.
        var confirmado = await _repositorio.Confirmar(
            idUsuario,
            idDireccion,
            idMetodoPago,
            costoEnvioCalculado,
            idMetodoPago == 4 ? null : comprobante);

        // NUE-03 y NUE-04: pago y factura en un solo aviso
        await AvisarAlCliente(confirmado.IdPedido, _plantillas.CompraConfirmada, "api/pedidos/confirmar");

        return confirmado;
    }

    // ------------------------------------------------------------
    // BT-09. HU-PED-005.
    // Consultar confirmacion de compra.
    // ------------------------------------------------------------

    public async Task<PedidoDetalleDto?> ConsultarConfirmacion(
        int idPedido,
        int idUsuario)
    {
        // Consultar las filas del procedimiento almacenado.
        var filas = await _repositorio.ConsultarConfirmacion(
            idPedido,
            idUsuario);

        // Si no existe o pertenece a otro usuario,
        // no se devuelve informacion.
        if (filas.Count == 0)
            return null;

        // La primera fila contiene el encabezado del pedido.
        var pedido = filas[0];

        // Reutilizar el DTO existente de detalle.
        var confirmacion = new PedidoDetalleDto
        {
            IdPedido = pedido.IdPedido,
            NumeroFactura = pedido.NumeroFactura ?? string.Empty,
            FechaPedido = pedido.FechaPedido,

            Subtotal = pedido.Subtotal,
            CostoEnvio = pedido.CostoEnvio,
            Total = pedido.Total,

            NombreEstado = pedido.NombreEstado,
            EstadoVisible = pedido.EstadoVisible,

            ClaseCssEstado = pedido.EstadoVisible switch
            {
                "Comprada" => "LenBadge--Exito",
                "En camino" => "LenBadge--Proceso",
                "Recibido" => "LenBadge--Exito",
                _ => "LenBadge--Neutro"
            },

            NombreMetodoPago = pedido.NombreMetodoPago
                ?? string.Empty,

            ComprobantePago = pedido.ComprobantePago,

            // Direccion utilizada para la compra.
            Direccion = new DireccionAdminDto
            {
                NombreDestinatario = pedido.NombreDestinatario,
                DireccionExacta = pedido.DireccionExacta,
                Referencia = pedido.Referencia,
                NombreDistrito = pedido.NombreDistrito,
                NombreCanton = pedido.NombreCanton,
                NombreProvincia = pedido.NombreProvincia
            },

            // Convertir las filas SQL en productos.
            Lineas = filas.Select(f => new LineaPedidoDto
            {
                IdProducto = f.IdProducto,
                NombreProducto = f.NombreProducto,
                RutaImagen = f.RutaImagen,
                Cantidad = f.Cantidad,
                PrecioUnitario = f.PrecioUnitario,
                SubtotalLinea = f.SubtotalLinea
            }).ToList()
        };

        return confirmacion;
    }

    // ------------------------------------------------------------
    // BT-11. Administracion
    // ------------------------------------------------------------

    // 4 es Cancelado en TB_ESTADO_PEDIDO
    private const int EstadoCancelado = 4;

    // HU-ADM-PED-003. Las mismas transiciones que valida SP_Pedido_CambiarEstado
    // (CA-5): Pagado -> En preparacion o Cancelado; En preparacion -> Entregado
    // o Cancelado; Entregado y Cancelado no tienen salida (CA-3). Aca solo se
    // usan para que la pantalla ofrezca las permitidas (CA-4): la regla que
    // manda es la del procedimiento
    private static readonly Dictionary<int, int[]> Transiciones = new()
    {
        [1] = [2, EstadoCancelado],
        [2] = [3, EstadoCancelado]
    };

    public async Task<List<PedidoAdminResumenDto>> ListarAdministracion(
        string? busqueda,
        int? idEstadoPedido,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        int pagina,
        int tamanoPagina)
    {
        if (fechaInicio.HasValue && fechaFin.HasValue && fechaInicio.Value.Date > fechaFin.Value.Date)
            throw new ExcepcionNegocio("La fecha de inicio no puede ser posterior a la de fin.");

        // CA-4. El procedimiento incluye el ultimo dia completo (< FechaFin + 1)
        return await _repositorio.ListarAdministracion(
            string.IsNullOrWhiteSpace(busqueda) ? null : busqueda.Trim(),
            idEstadoPedido,
            fechaInicio?.Date,
            fechaFin?.Date,
            pagina,
            Math.Clamp(tamanoPagina, 1, 50));
    }

    public async Task<PedidoAdminDetalleDto?> ObtenerDetalleAdministracion(int idPedido)
    {
        var filas = await _repositorio.ObtenerDetalleAdministracion(idPedido);

        if (filas.Count == 0)
            return null;

        var detalle = new PedidoAdminDetalleDto();
        Armar(detalle, filas);

        var cliente = filas[0];
        detalle.IdUsuario = cliente.IdUsuario;
        detalle.NombreCliente = cliente.NombreCliente;
        detalle.CorreoCliente = cliente.CorreoCliente;
        detalle.TelefonoCliente = cliente.TelefonoCliente;

        if (Transiciones.TryGetValue(detalle.IdEstadoPedido, out var siguientes))
        {
            var estados = await _repositorio.ListarEstados();
            detalle.EstadosSiguientes = estados
                .Where(e => siguientes.Contains(e.IdEstadoPedido))
                .ToList();
        }

        detalle.Historial = await _repositorio.ListarHistorial(idPedido);

        return detalle;
    }

    public async Task<List<EstadoPedidoDto>> ListarEstados()
    {
        return await _repositorio.ListarEstados();
    }

    public async Task CambiarEstado(int idUsuarioAccion, int idPedido, CambiarEstadoPedidoDto datos)
    {
        var motivo = string.IsNullOrWhiteSpace(datos.MotivoCancelacion) ? null : datos.MotivoCancelacion.Trim();

        // HU-ADM-PED-004 CA-1. El procedimiento lo vuelve a revisar
        if (datos.IdEstadoNuevo == EstadoCancelado && motivo is null)
            throw new ExcepcionNegocio("Para cancelar un pedido hay que indicar el motivo.");

        // el motivo solo se guarda al cancelar (CK_Pedido_MotivoSoloCancelado)
        await _repositorio.CambiarEstado(
            idUsuarioAccion,
            idPedido,
            datos.IdEstadoNuevo,
            datos.IdEstadoNuevo == EstadoCancelado ? motivo : null);

        // NUE-02
        await AvisarAlCliente(idPedido, _plantillas.CambioEstado, $"api/pedidos/{idPedido}/estado");
    }

    // Se llama despues de que el procedimiento confirmo: el pedido ya cambio. Si el aviso
    // no se puede armar o encolar, se registra y la operacion sigue valiendo (DEC-L-13)
    private async Task AvisarAlCliente(int idPedido, Func<PedidoAdminDetalleDto, CorreoPendiente?> plantilla, string origen)
    {
        try
        {
            var pedido = await ObtenerDetalleAdministracion(idPedido);
            var correo = pedido is null ? null : plantilla(pedido);

            if (correo is not null)
                _colaCorreo.Encolar(correo);
        }
        catch (Exception error)
        {
            await _registroErrores.Registrar(error, origen, null);
        }
    }
}
