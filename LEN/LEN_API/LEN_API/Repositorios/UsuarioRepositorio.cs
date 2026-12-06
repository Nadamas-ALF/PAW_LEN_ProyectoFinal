using LEN_API.Datos;
using LEN_API.Datos.Entidades;
using LEN_API.Dtos;

namespace LEN_API.Repositorios;

public class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly ContextoLen _contexto;

    public UsuarioRepositorio(ContextoLen contexto)
    {
        _contexto = contexto;
    }

    public async Task<int> Registrar(RegistroDto datos, string contrasenaHash)
    {
        // la interpolacion de SqlQuery se convierte en parametros, no en texto concatenado
        var filas = await _contexto.Database.SqlQuery<RegistroRespuestaDto>($@"
            EXEC dbo.SP_Usuario_Registrar
                @Nombre = {datos.Nombre},
                @Apellido = {datos.Apellido},
                @Cedula = {datos.Cedula},
                @Telefono = {datos.Telefono},
                @Correo = {datos.Correo},
                @ContrasenaHash = {contrasenaHash}").ToListAsync();

        return filas.Single().IdUsuario;
    }

    public async Task<TB_USUARIO?> ObtenerPorCorreo(string correo)
    {
        return await _contexto.TB_USUARIO
            .AsNoTracking()
            .Include(u => u.IdRolNavigation)
            .FirstOrDefaultAsync(u => u.Correo == correo);
    }

    public async Task<TB_USUARIO?> ObtenerPorId(int idUsuario)
    {
        return await _contexto.TB_USUARIO
            .AsNoTracking()
            .Include(u => u.IdRolNavigation)
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);
    }

    public async Task AsignarContrasenaTemporal(int idUsuarioAccion, int idUsuario, string contrasenaHash, DateTime vigencia, bool conservarActual)
    {
        await _contexto.Database.ExecuteSqlAsync($@"
            EXEC dbo.SP_Usuario_AsignarContrasenaTemporal
                @IdUsuarioAccion = {idUsuarioAccion},
                @IdUsuario = {idUsuario},
                @ContrasenaHash = {contrasenaHash},
                @Vigencia = {vigencia},
                @ConservarActual = {conservarActual}");
    }

    public async Task RestablecerContrasena(int idUsuarioAccion, int idUsuario, string contrasenaHash)
    {
        await _contexto.Database.ExecuteSqlAsync($@"
            EXEC dbo.SP_Usuario_RestablecerContrasena
                @IdUsuarioAccion = {idUsuarioAccion},
                @IdUsuario = {idUsuario},
                @ContrasenaHash = {contrasenaHash}");
    }

    public async Task<List<RolDto>> ListarRoles()
    {
        return await _contexto.Database
            .SqlQuery<RolDto>($"EXEC dbo.SP_Rol_Listar")
            .ToListAsync();
    }

    public async Task<List<UsuarioAdminDto>> Listar()
    {
        return await _contexto.Database
            .SqlQuery<UsuarioAdminDto>($"EXEC dbo.SP_Usuario_Listar")
            .ToListAsync();
    }


    public async Task<int> RegistrarDesdeAdministracion(
    int idUsuarioAccion,
    CrearUsuarioAdminDto datos,
    string contrasenaHash)
    {
        var filas = await _contexto.Database.SqlQuery<RegistroRespuestaDto>($@"
        EXEC dbo.SP_Usuario_RegistrarDesdeAdministracion
            @IdUsuarioAccion = {idUsuarioAccion},
            @Nombre = {datos.Nombre},
            @Apellido = {datos.Apellido},
            @Cedula = {datos.Cedula},
            @Telefono = {datos.Telefono},
            @Correo = {datos.Correo},
            @ContrasenaHash = {contrasenaHash},
            @IdRol = {datos.IdRol},
            @Activo = {datos.Activo}
    ").ToListAsync();

        return filas.Single().IdUsuario;
    }


    public async Task ActualizarDesdeAdministracion(
    int idUsuarioAccion,
    int idUsuario,
    ActualizarUsuarioAdminDto datos)
    {
        await _contexto.Database.ExecuteSqlAsync($@"
        EXEC dbo.SP_Usuario_Actualizar
            @IdUsuarioAccion = {idUsuarioAccion},
            @IdUsuario = {idUsuario},
            @Nombre = {datos.Nombre},
            @Apellido = {datos.Apellido},
            @Cedula = {datos.Cedula},
            @Telefono = {datos.Telefono},
            @Correo = {datos.Correo},
            @IdRol = {datos.IdRol},
            @Activo = {datos.Activo}");
    }


    public async Task CambiarActivo(int idUsuarioAccion, int idUsuario)
    {
        await _contexto.Database.ExecuteSqlAsync($@"
        EXEC dbo.SP_Usuario_CambiarActivo
            @IdUsuarioAccion = {idUsuarioAccion},
            @IdUsuario = {idUsuario}");
    }
}
