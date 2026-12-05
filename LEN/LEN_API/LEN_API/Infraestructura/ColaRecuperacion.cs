using System.Threading.Channels;

namespace LEN_API.Infraestructura;

// Las recuperaciones pedidas, a la espera de ProcesadorRecuperacion. El endpoint solo
// encola y responde: asi tarda lo mismo exista el correo o no (ERR-05)
public class ColaRecuperacion
{
    // con tope, para que una rafaga de pedidos no llene la memoria
    private readonly Channel<string> _canal = Channel.CreateBounded<string>(
        new BoundedChannelOptions(100) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    // false si la cola esta llena y el pedido se descarto
    public bool Encolar(string correo) => _canal.Writer.TryWrite(correo);

    public IAsyncEnumerable<string> Leer(CancellationToken detener) => _canal.Reader.ReadAllAsync(detener);
}
