namespace LEN_API.Infraestructura;

// Manda los correos de ColaCorreo fuera de la peticion. Un envio que falla se registra y
// no se reintenta: la operacion que lo disparo ya quedo hecha
public class ProcesadorCorreo : BackgroundService
{
    private readonly ColaCorreo _cola;
    private readonly IServicioCorreo _correo;
    private readonly IRegistroErrores _registroErrores;

    public ProcesadorCorreo(ColaCorreo cola, IServicioCorreo correo, IRegistroErrores registroErrores)
    {
        _cola = cola;
        _correo = correo;
        _registroErrores = registroErrores;
    }

    protected override async Task ExecuteAsync(CancellationToken detener)
    {
        await foreach (var pendiente in _cola.Leer(detener))
        {
            // una excepcion que escapa de aca detiene el API
            try
            {
                await _correo.Enviar(pendiente.Destino, pendiente.Asunto, pendiente.Texto, pendiente.Html);
            }
            catch (Exception error)
            {
                await _registroErrores.Registrar(error, $"correo: {pendiente.Asunto}", null);
            }
        }
    }
}
