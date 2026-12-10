using System.Threading.Channels;

namespace LEN_API.Infraestructura;

// Un correo listo para salir: destino, asunto y las dos versiones del cuerpo
public record CorreoPendiente(string Destino, string Asunto, string Texto, string Html);

// Los avisos al cliente, a la espera de ProcesadorCorreo. La operacion que los dispara ya
// se confirmo en la base y no espera al servidor de correo (DEC-L-13)
public class ColaCorreo
{
    private readonly Channel<CorreoPendiente> _canal = Channel.CreateBounded<CorreoPendiente>(
        new BoundedChannelOptions(500) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    // Si la cola esta llena lanza, para que quien encola lo registre en TB_ERROR
    public void Encolar(CorreoPendiente correo)
    {
        if (!_canal.Writer.TryWrite(correo))
            throw new InvalidOperationException("La cola de correos esta llena y el aviso se descarto.");
    }

    public IAsyncEnumerable<CorreoPendiente> Leer(CancellationToken detener) => _canal.Reader.ReadAllAsync(detener);
}
