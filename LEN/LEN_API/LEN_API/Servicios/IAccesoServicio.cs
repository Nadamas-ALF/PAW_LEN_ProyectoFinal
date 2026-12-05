using LEN_API.Dtos;

namespace LEN_API.Servicios;

public interface IAccesoServicio
{
    // Calcula el hash y registra un cliente. Devuelve el IdUsuario
    Task<int> Registrar(RegistroDto datos);

    // Devuelve la sesion, o null si el correo o la contrasena no corresponden, la cuenta esta
    // inactiva o la temporal esta vencida. Todos dan el mismo null (RQNF-SEC-005)
    Task<SesionDto?> IniciarSesion(IniciarSesionDto datos);

    // HU-ACC-004. Solo encola el pedido y vuelve: exista el correo o no, falle el envio o no,
    // el que llama responde lo mismo y en el mismo tiempo (RQNF-SEC-005, ERR-05)
    Task Recuperar(string correo);

    // Lo que hacia Recuperar, ahora desde ProcesadorRecuperacion. Un fallo de envio queda en
    // TB_ERROR y no cambia nada. La contrasena de siempre sigue sirviendo (ERR-03)
    Task ProcesarRecuperacion(string correo);

    // HU-ACC-006 y HU-CLI-003. sesionConTemporal es la marca del token, no la de la cuenta: con
    // una temporal pendiente se puede entrar con la de siempre, y ahi se pide la actual.
    // Devuelve una sesion nueva: el token viejo todavia dice que la contrasena es temporal
    Task<SesionDto> CambiarContrasena(int idUsuario, bool sesionConTemporal, CambiarContrasenaDto datos);
}
