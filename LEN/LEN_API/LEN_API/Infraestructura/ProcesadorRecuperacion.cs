using LEN_API.Servicios;

namespace LEN_API.Infraestructura;

// Atiende la cola de recuperaciones fuera de la peticion. Cada pedido en su propio alcance,
// porque el contexto de EF y los servicios son por peticion
public class ProcesadorRecuperacion : BackgroundService
{
    private readonly ColaRecuperacion _cola;
    private readonly IServiceScopeFactory _alcances;
    private readonly IRegistroErrores _registroErrores;

    public ProcesadorRecuperacion(ColaRecuperacion cola, IServiceScopeFactory alcances, IRegistroErrores registroErrores)
    {
        _cola = cola;
        _alcances = alcances;
        _registroErrores = registroErrores;
    }

    protected override async Task ExecuteAsync(CancellationToken detener)
    {
        await foreach (var correo in _cola.Leer(detener))
        {
            // un fallo no puede cortar el ciclo: una excepcion que escapa de aca detiene el API
            try
            {
                using var alcance = _alcances.CreateScope();
                var servicio = alcance.ServiceProvider.GetRequiredService<IAccesoServicio>();
                await servicio.ProcesarRecuperacion(correo);
            }
            catch (Exception error)
            {
                await _registroErrores.Registrar(error, "api/acceso/recuperacion", null);
            }
        }
    }
}
