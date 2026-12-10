using LEN_API.Datos.Entidades;
using LEN_API.Dtos;
using LEN_API.Infraestructura;
using LEN_API.Repositorios;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace LEN_API.Servicios;

public class AccesoServicio : IAccesoServicio
{
    private readonly IUsuarioRepositorio _repositorio;
    private readonly IPasswordHasher<string> _hasher;
    private readonly IEmisorToken _emisor;
    private readonly IServicioCorreo _correo;
    private readonly IRegistroErrores _registroErrores;
    private readonly OpcionesCorreo _opcionesCorreo;
    private readonly OpcionesContrasenaTemporal _opcionesTemporal;
    private readonly ColaRecuperacion _colaRecuperacion;
    private readonly ColaCorreo _colaCorreo;
    private readonly PlantillasCorreo _plantillas;

    // Hash de relleno: cuando el correo no existe se verifica contra este para que
    // responder tarde lo mismo y el tiempo no delate si la cuenta existe
    private readonly string _hashRelleno;

    public AccesoServicio(
        IUsuarioRepositorio repositorio,
        IPasswordHasher<string> hasher,
        IEmisorToken emisor,
        IServicioCorreo correo,
        IRegistroErrores registroErrores,
        IOptions<OpcionesCorreo> opcionesCorreo,
        IOptions<OpcionesContrasenaTemporal> opcionesTemporal,
        ColaRecuperacion colaRecuperacion,
        ColaCorreo colaCorreo,
        PlantillasCorreo plantillas)
    {
        _repositorio = repositorio;
        _hasher = hasher;
        _emisor = emisor;
        _correo = correo;
        _registroErrores = registroErrores;
        _opcionesCorreo = opcionesCorreo.Value;
        _opcionesTemporal = opcionesTemporal.Value;
        _colaRecuperacion = colaRecuperacion;
        _colaCorreo = colaCorreo;
        _plantillas = plantillas;
        _hashRelleno = hasher.HashPassword(string.Empty, Guid.NewGuid().ToString());
    }

    public async Task<int> Registrar(RegistroDto datos)
    {
        var hash = _hasher.HashPassword(string.Empty, datos.Contrasena);
        var idUsuario = await _repositorio.Registrar(datos, hash);

        // NUE-01. La cuenta ya existe: si el aviso no se puede encolar, se registra y el
        // registro sigue valiendo
        try
        {
            _colaCorreo.Encolar(_plantillas.Bienvenida(datos.Nombre.Trim(), datos.Correo.Trim()));
        }
        catch (Exception error)
        {
            await _registroErrores.Registrar(error, "api/acceso/registro", datos.Correo);
        }

        return idUsuario;
    }

    public async Task<SesionDto?> IniciarSesion(IniciarSesionDto datos)
    {
        var usuario = await _repositorio.ObtenerPorCorreo(datos.Correo.Trim().ToLowerInvariant());
        var activo = usuario is { Activo: true };

        // Se verifican siempre las dos, contra el relleno si no hay hash, para que el tiempo
        // no delate si la cuenta existe ni si tiene una temporal pendiente
        var hashTemporal = activo && usuario!.TieneContrasenaTemporal ? usuario.ContrasenaTemporalHash : null;
        var coincideTemporal = Coincide(hashTemporal ?? _hashRelleno, datos.Contrasena) && hashTemporal is not null;
        var coincideActual = Coincide(activo ? usuario!.ContrasenaHash : _hashRelleno, datos.Contrasena);

        if (!activo)
            return null;

        // La temporal va primero: cuando la asigno el administrador tambien es la de siempre,
        // y entrar con ella tiene que obligar al cambio
        if (coincideTemporal)
        {
            // HU-ACC-005. Vencida significa vencida: no entra, y hay que pedir otra
            return TemporalVencida(usuario!) ? null : ArmarSesion(usuario!, conTemporal: true);
        }

        return coincideActual ? ArmarSesion(usuario!, conTemporal: false) : null;
    }

    public async Task Recuperar(string correo)
    {
        if (!_colaRecuperacion.Encolar(correo.Trim().ToLowerInvariant()))
        {
            // cola llena: el pedido se pierde, y se deja rastro para saber que paso
            await _registroErrores.Registrar(
                new InvalidOperationException("La cola de recuperacion esta llena y se descarto un pedido."),
                "api/acceso/recuperacion", null);
        }
    }

    public async Task ProcesarRecuperacion(string correo)
    {
        var usuario = await _repositorio.ObtenerPorCorreo(correo);
        if (usuario is not { Activo: true }) return;

        var temporal = GeneradorContrasena.Temporal();
        var vigencia = DateTime.Now.AddHours(_opcionesTemporal.Horas);

        try
        {
            // El envio va primero (DEC-L-03): si falla, no queda una temporal que nadie recibio.
            // La de siempre no se toca, porque esto lo puede pedir cualquiera (ERR-03)
            await _correo.Enviar(usuario.Correo, "Su contraseña temporal de LEN Accessories",
                ArmarCuerpo(usuario.Nombre, temporal, vigencia));

            await _repositorio.AsignarContrasenaTemporal(
                usuario.IdUsuario, usuario.IdUsuario, _hasher.HashPassword(string.Empty, temporal), vigencia,
                conservarActual: true);
        }
        catch (Exception error)
        {
            // el que llama responde igual: decir que fallo confirmaria que el correo esta registrado
            await _registroErrores.Registrar(error, "api/acceso/recuperacion", null);
        }
    }

    public async Task<SesionDto> CambiarContrasena(int idUsuario, bool sesionConTemporal, CambiarContrasenaDto datos)
    {
        var usuario = await _repositorio.ObtenerPorId(idUsuario);

        if (usuario is not { Activo: true })
            throw new ExcepcionNegocio("El usuario indicado no existe o está inactivo.");

        if (sesionConTemporal)
        {
            // la temporal con que entro ya se cambio en otra sesion
            if (!usuario.TieneContrasenaTemporal)
                throw new ExcepcionNegocio("La contraseña temporal ya no está vigente. Inicie sesión de nuevo.");

            if (TemporalVencida(usuario))
                throw new ExcepcionNegocio("La contraseña temporal venció. Solicite una nueva.");
        }
        else if (string.IsNullOrEmpty(datos.ContrasenaActual) || !Coincide(usuario.ContrasenaHash, datos.ContrasenaActual))
        {
            throw new ExcepcionNegocio("La contraseña actual no es correcta.");
        }

        // si la nueva fuera igual a la temporal, el cambio obligatorio no cambiaria nada
        var hashVigente = sesionConTemporal ? usuario.ContrasenaTemporalHash! : usuario.ContrasenaHash;
        if (Coincide(hashVigente, datos.Contrasena))
            throw new ExcepcionNegocio("La nueva contraseña debe ser distinta de la actual.");

        await _repositorio.RestablecerContrasena(idUsuario, idUsuario, _hasher.HashPassword(string.Empty, datos.Contrasena));

        // se vuelve a leer: la sesion nueva tiene que salir de lo que quedo en la base
        var actualizado = await _repositorio.ObtenerPorId(idUsuario);
        return ArmarSesion(actualizado!, conTemporal: false);
    }

    private bool Coincide(string hash, string contrasena) =>
        _hasher.VerifyHashedPassword(string.Empty, hash, contrasena) != PasswordVerificationResult.Failed;

    private static bool TemporalVencida(TB_USUARIO usuario) =>
        usuario.TieneContrasenaTemporal
        && usuario.VigenciaContrasenaTemporal is { } vigencia
        && vigencia < DateTime.Now;

    private SesionDto ArmarSesion(TB_USUARIO usuario, bool conTemporal)
    {
        var (token, expira) = _emisor.Emitir(usuario, conTemporal);

        return new SesionDto
        {
            Token = token,
            Expira = expira,
            IdUsuario = usuario.IdUsuario,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Correo = usuario.Correo,
            IdRol = usuario.IdRol,
            NombreRol = usuario.IdRolNavigation.Nombre,
            TieneContrasenaTemporal = conTemporal
        };
    }

    private string ArmarCuerpo(string nombre, string temporal, DateTime vigencia) =>
        $"Hola, {nombre}.\n\n" +
        "Recibimos una solicitud para recuperar el acceso a su cuenta de LEN Accessories.\n\n" +
        $"Su contraseña temporal es: {temporal}\n" +
        $"Sirve hasta el {vigencia:dd/MM/yyyy HH:mm}. Al entrar le vamos a pedir que escriba una definitiva.\n\n" +
        (string.IsNullOrWhiteSpace(_opcionesCorreo.UrlInicioSesion) ? string.Empty : $"Inicie sesión aquí: {_opcionesCorreo.UrlInicioSesion}\n\n") +
        "Su contraseña de siempre sigue funcionando: la temporal solo hace falta si no la recuerda.\n" +
        "Si usted no lo solicitó, puede ignorar este mensaje.\n";
}
