namespace LEN_API.Infraestructura;

public interface IServicioCorreo
{
    // Envia un correo y espera a que el servidor lo acepte. Si no sale, lanza: quien llama
    // decide que hacer (el orden de cada flujo esta en DEC-L-03). Con cuerpoHtml el correo
    // lleva las dos versiones y el cliente de correo elige cual mostrar
    Task Enviar(string destino, string asunto, string cuerpo, string? cuerpoHtml = null);
}
