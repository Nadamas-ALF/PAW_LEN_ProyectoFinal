namespace LEN_API.Repositorios;

public interface ISesionRepositorio
{
    // Lectura por EF sobre UQ_SesionRevocada_Jti
    Task<bool> EstaRevocada(Guid jti);

    // Alta por EF en TB_SESION_REVOCADA. Si el token ya estaba revocado no hace nada.
    // De paso borra las filas de tokens vencidos
    Task Revocar(Guid jti, int idUsuario, DateTime fechaVencimiento);
}
