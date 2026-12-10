using System.Globalization;
using System.Net;
using System.Text;
using LEN_API.Dtos;
using Microsoft.Extensions.Options;

namespace LEN_API.Infraestructura;

// Los avisos al cliente (DEC-L-13), cada uno en HTML y en texto plano. Todo dato que viene
// de la base o del usuario pasa por Html() antes de entrar al HTML: un nombre de producto
// con etiquetas no puede cambiar el correo.
// Los estilos van en linea porque los clientes de correo ignoran las hojas de estilo.
// Los colores son los tokens de len.css
public class PlantillasCorreo
{
    private const string Neutro = "#FAF9F6";
    private const string Tinta = "#29272B";
    private const string Frambuesa = "#DF4661";
    private const string Accion = "#B92E4A";
    private const string Borde = "#E6E1DA";
    private const string Suave = "#6B6670";

    // 2 En preparacion, 3 Entregado y 4 Cancelado en TB_ESTADO_PEDIDO
    private const int EstadoEnPreparacion = 2;
    private const int EstadoEntregado = 3;
    private const int EstadoCancelado = 4;

    private readonly OpcionesCorreo _opciones;

    public PlantillasCorreo(IOptions<OpcionesCorreo> opciones)
    {
        _opciones = opciones.Value;
    }

    // NUE-01
    public CorreoPendiente Bienvenida(string nombre, string correo)
    {
        var parrafos = new[]
        {
            $"Su cuenta quedó creada con el correo {correo}.",
            "Ya puede guardar sus piezas favoritas, comprar y seguir sus pedidos desde su cuenta.",
            "Si usted no creó esta cuenta, responda a este correo y la revisamos."
        };

        return Armar(correo, "Le damos la bienvenida a LEN Accessories", nombre,
            parrafos, bloqueHtml: null, bloqueTexto: null,
            "Iniciar sesión", _opciones.UrlInicioSesion);
    }

    // NUE-03 y NUE-04: el pago y la factura nacen con el pedido, en la misma transaccion
    public CorreoPendiente CompraConfirmada(PedidoAdminDetalleDto pedido)
    {
        var parrafos = new[]
        {
            $"Su compra quedó confirmada con el pedido #{pedido.IdPedido}. Este es el resumen.",
            "Le vamos a escribir de nuevo cuando su pedido vaya en camino."
        };

        var html = new StringBuilder();
        var texto = new StringBuilder();

        AgregarDatos(html, texto, "Pago",
        [
            ("Factura", pedido.NumeroFactura ?? "-"),
            ("Fecha", pedido.FechaPedido.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)),
            ("Método", pedido.NombreMetodoPago ?? "-"),
            ("Comprobante", Comprobante(pedido.NombreMetodoPago, pedido.ComprobantePago)),
            ("Estado del pago", pedido.EstadoPago ?? "-")
        ]);

        AgregarLineas(html, texto, pedido);

        var d = pedido.Direccion;
        AgregarDatos(html, texto, "Envío",
        [
            ("Para", d.NombreDestinatario),
            ("Dirección", $"{d.DireccionExacta}, {d.NombreDistrito}, {d.NombreCanton}, {d.NombreProvincia}"),
            ("Referencia", string.IsNullOrWhiteSpace(d.Referencia) ? "-" : d.Referencia)
        ]);

        return Armar(pedido.CorreoCliente,
            $"Pedido #{pedido.IdPedido} confirmado - Factura {pedido.NumeroFactura}",
            pedido.NombreCliente, parrafos, html.ToString(), texto.ToString(),
            "Ver mi pedido", UrlPedido(pedido.IdPedido));
    }

    // NUE-02. Null para un estado que no se avisa
    public CorreoPendiente? CambioEstado(PedidoAdminDetalleDto pedido)
    {
        string asunto;
        var parrafos = new List<string>();

        switch (pedido.IdEstadoPedido)
        {
            case EstadoEnPreparacion:
                asunto = $"Su pedido #{pedido.IdPedido} va en camino";
                parrafos.Add("Ya estamos preparando su pedido para enviarlo.");
                break;

            case EstadoEntregado:
                asunto = $"Su pedido #{pedido.IdPedido} fue entregado";
                parrafos.Add("Su pedido llegó a su destino. Esperamos que disfrute sus piezas.");
                break;

            case EstadoCancelado:
                asunto = $"Su pedido #{pedido.IdPedido} fue cancelado";
                parrafos.Add("Su pedido fue cancelado.");
                if (!string.IsNullOrWhiteSpace(pedido.MotivoCancelacion))
                    parrafos.Add($"Motivo: {pedido.MotivoCancelacion}");
                if (pedido.EstadoPago == "Anulado")
                    parrafos.Add($"El pago y la factura {pedido.NumeroFactura} quedaron anulados.");
                parrafos.Add("Si tiene alguna duda, responda a este correo.");
                break;

            default:
                return null;
        }

        var html = new StringBuilder();
        var texto = new StringBuilder();

        AgregarDatos(html, texto, "Pedido",
        [
            ("Número", $"#{pedido.IdPedido}"),
            ("Factura", pedido.NumeroFactura ?? "-"),
            ("Fecha de compra", pedido.FechaPedido.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
            ("Total", Colones(pedido.Total)),
            ("Estado", pedido.EstadoVisible)
        ]);

        return Armar(pedido.CorreoCliente, asunto, pedido.NombreCliente, parrafos,
            html.ToString(), texto.ToString(), "Ver mi pedido", UrlPedido(pedido.IdPedido));
    }

    private string UrlPedido(int idPedido) =>
        string.IsNullOrEmpty(_opciones.UrlSitio) ? string.Empty : $"{_opciones.UrlSitio}/Cliente/PedidoDetalle?idPedido={idPedido}";

    // El comprobante de tarjeta guarda solo los ultimos cuatro digitos (BT-09)
    private static string Comprobante(string? metodo, string? comprobante)
    {
        if (string.IsNullOrWhiteSpace(comprobante)) return "-";
        return metodo?.StartsWith("Tarjeta", StringComparison.OrdinalIgnoreCase) == true
            ? $"Terminada en {comprobante}"
            : comprobante;
    }

    // La estructura comun: encabezado con la marca, saludo, parrafos, un bloque propio de
    // cada aviso, el boton y el pie
    private static CorreoPendiente Armar(string destino, string asunto, string nombre,
        IEnumerable<string> parrafos, string? bloqueHtml, string? bloqueTexto,
        string textoBoton, string urlBoton)
    {
        var html = new StringBuilder();
        var texto = new StringBuilder();

        texto.Append($"Hola, {nombre}.\n\n");
        foreach (var parrafo in parrafos)
            texto.Append(parrafo).Append("\n\n");
        if (bloqueTexto is not null)
            texto.Append(bloqueTexto);
        if (!string.IsNullOrEmpty(urlBoton))
            texto.Append($"{textoBoton}: {urlBoton}\n\n");
        texto.Append("LEN Accessories\nBisutería artesanal hecha a mano.\n");

        html.Append($"""
            <!DOCTYPE html>
            <html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{Html(asunto)}</title></head>
            <body style="margin:0;padding:0;background:{Neutro};">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:{Neutro};">
            <tr><td align="center" style="padding:24px 12px;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;background:#FFFFFF;border:1px solid {Borde};border-radius:16px;font-family:'DM Sans',Arial,Helvetica,sans-serif;color:{Tinta};font-size:15px;line-height:1.55;">
            <tr><td style="padding:24px 28px 8px;border-bottom:3px solid {Frambuesa};">
            <span style="font-family:'Instrument Serif',Georgia,'Times New Roman',serif;font-size:26px;color:{Frambuesa};">LEN Accessories</span>
            </td></tr>
            <tr><td style="padding:24px 28px 8px;">
            <p style="margin:0 0 14px;font-size:17px;font-weight:bold;">Hola, {Html(nombre)}.</p>
            """);

        foreach (var parrafo in parrafos)
            html.Append($"<p style=\"margin:0 0 14px;\">{Html(parrafo)}</p>\n");

        if (bloqueHtml is not null)
            html.Append(bloqueHtml);

        if (!string.IsNullOrEmpty(urlBoton))
            html.Append($"""
                <p style="margin:22px 0 8px;"><a href="{Html(urlBoton)}" style="display:inline-block;background:{Accion};color:#FFFFFF;text-decoration:none;font-weight:bold;padding:12px 22px;border-radius:999px;">{Html(textoBoton)}</a></p>
                """);

        html.Append($"""
            </td></tr>
            <tr><td style="padding:16px 28px 24px;color:{Suave};font-size:13px;">
            LEN Accessories &middot; Bisuter&iacute;a artesanal hecha a mano.
            </td></tr>
            </table>
            </td></tr>
            </table>
            </body></html>
            """);

        return new CorreoPendiente(destino, asunto, texto.ToString(), html.ToString());
    }

    private static void AgregarDatos(StringBuilder html, StringBuilder texto, string titulo,
        IEnumerable<(string Etiqueta, string Valor)> filas)
    {
        html.Append($"<h2 style=\"margin:22px 0 8px;font-size:15px;color:{Accion};\">{Html(titulo)}</h2>\n");
        html.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"border-top:1px solid {Borde};\">\n");
        texto.Append($"{titulo.ToUpperInvariant()}\n");

        foreach (var (etiqueta, valor) in filas)
        {
            html.Append($"<tr><td style=\"padding:6px 0;color:{Suave};width:40%;vertical-align:top;border-bottom:1px solid {Borde};\">{Html(etiqueta)}</td>" +
                        $"<td style=\"padding:6px 0;vertical-align:top;border-bottom:1px solid {Borde};\">{Html(valor)}</td></tr>\n");
            texto.Append($"{etiqueta}: {valor}\n");
        }

        html.Append("</table>\n");
        texto.Append('\n');
    }

    private static void AgregarLineas(StringBuilder html, StringBuilder texto, PedidoDetalleDto pedido)
    {
        html.Append($"<h2 style=\"margin:22px 0 8px;font-size:15px;color:{Accion};\">Productos</h2>\n");
        html.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"border-top:1px solid {Borde};\">\n");
        texto.Append("PRODUCTOS\n");

        foreach (var linea in pedido.Lineas)
        {
            html.Append($"<tr><td style=\"padding:6px 0;border-bottom:1px solid {Borde};\">{Html(linea.NombreProducto)} &times; {linea.Cantidad}</td>" +
                        $"<td align=\"right\" style=\"padding:6px 0;border-bottom:1px solid {Borde};white-space:nowrap;\">{Html(Colones(linea.SubtotalLinea))}</td></tr>\n");
            texto.Append($"{linea.NombreProducto} x {linea.Cantidad}: {Colones(linea.SubtotalLinea)}\n");
        }

        foreach (var (etiqueta, monto, fuerte) in new[]
                 {
                     ("Subtotal", pedido.Subtotal, false),
                     ("Envío", pedido.CostoEnvio, false),
                     ("Total", pedido.Total, true)
                 })
        {
            var peso = fuerte ? "font-weight:bold;" : string.Empty;
            html.Append($"<tr><td style=\"padding:6px 0;{peso}\">{Html(etiqueta)}</td>" +
                        $"<td align=\"right\" style=\"padding:6px 0;white-space:nowrap;{peso}\">{Html(Colones(monto))}</td></tr>\n");
            texto.Append($"{etiqueta}: {Colones(monto)}\n");
        }

        html.Append("</table>\n");
        texto.Append('\n');
    }

    private static string Html(string? valor) => WebUtility.HtmlEncode(valor ?? string.Empty);

    // El mismo formato que FormatoMoneda del Web, que el API no puede referenciar: 8 500,00
    private static string Colones(decimal monto)
    {
        var partes = monto.ToString("N2", CultureInfo.InvariantCulture).Split('.');
        return $"₡{partes[0].Replace(',', ' ')},{partes[1]}";
    }
}
