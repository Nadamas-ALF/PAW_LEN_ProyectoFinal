using LEN_API.Datos.Entidades;

namespace LEN_API.Infraestructura;

public interface IEmisorToken
{
    // Firma un JWT con los claims del contrato y devuelve cuando vence. conTemporal dice si
    // la sesion se abrio con la contrasena temporal: no basta la marca de la cuenta, porque
    // con una temporal pendiente la contrasena de siempre tambien sirve
    (string Token, DateTime Expira) Emitir(TB_USUARIO usuario, bool conTemporal);
}
