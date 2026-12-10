using LEN_API.Datos;
using LEN_API.Dtos;
using LEN_API.Infraestructura;
using LEN_API.Repositorios;
using System.Text;
using LEN_API.Servicios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var cadenaConexion = builder.Configuration.GetConnectionString("BD_LEN")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:BD_LEN. Ver el LEEME.txt de BaseDeDatos.");

// la fabrica sirve al registro de errores (conexion propia); el contexto con
// alcance de peticion sale de la misma fabrica para compartir opciones
builder.Services.AddDbContextFactory<ContextoLen>(opciones => opciones.UseSqlServer(cadenaConexion));
builder.Services.AddScoped(proveedor => proveedor.GetRequiredService<IDbContextFactory<ContextoLen>>().CreateDbContext());

var opcionesJwt = builder.Configuration.GetSection("Jwt").Get<OpcionesJwt>() ?? new OpcionesJwt();
opcionesJwt.Validar();
builder.Services.Configure<OpcionesJwt>(builder.Configuration.GetSection("Jwt"));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        // sin esto el handler renombra los claims y los nombres del contrato dejan de existir
        opciones.MapInboundClaims = false;
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = opcionesJwt.Emisor,
            ValidateAudience = true,
            ValidAudience = opcionesJwt.Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opcionesJwt.Llave)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "Correo",
            RoleClaimType = "NombreRol"
        };

        // La firma sola no alcanza: un token cerrado antes de vencer tiene que dejar de servir
        opciones.Events = new JwtBearerEvents
        {
            OnTokenValidated = async contexto =>
            {
                var sesiones = contexto.HttpContext.RequestServices.GetRequiredService<ISesionServicio>();
                if (!await sesiones.EstaVigente(contexto.Principal!))
                    contexto.Fail("La sesion fue cerrada.");
            }
        };
    });

// acceso denegado por defecto: lo publico se marca a mano con [AllowAnonymous]
// Una sesion con contrasena temporal pendiente no pasa de aca: solo puede cambiarla.
// Esa regla vive en el API y no solo en la pantalla (HU-ACC-006)
var politicaNormal = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .RequireAssertion(contexto => contexto.User.FindFirst("TieneContrasenaTemporal")?.Value != "true")
    .Build();

builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(politicaNormal)
    .SetFallbackPolicy(politicaNormal)
    .AddPolicy(ManejadorContrasenaTemporal.PoliticaCualquierSesion, politica => politica.RequireAuthenticatedUser());

// La politica por defecto no llega a un [Authorize(Roles = ...)]: este manejador si (ERR-11)
builder.Services.AddSingleton<IAuthorizationHandler, ManejadorContrasenaTemporal>();

builder.Services.Configure<OpcionesCorreo>(builder.Configuration.GetSection("Correo"));
builder.Services.Configure<OpcionesContrasenaTemporal>(builder.Configuration.GetSection("ContrasenaTemporal"));
builder.Services.AddSingleton<IServicioCorreo, ServicioCorreo>();

builder.Services.AddSingleton<IPasswordHasher<string>, PasswordHasher<string>>();
builder.Services.AddSingleton<IEmisorToken, EmisorToken>();
builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
builder.Services.AddScoped<IAccesoServicio, AccesoServicio>();
builder.Services.AddScoped<IUsuarioServicio, UsuarioServicio>();

builder.Services.AddScoped<ISesionRepositorio, SesionRepositorio>();
builder.Services.AddScoped<ISesionServicio, SesionServicio>();

// La recuperacion responde enseguida y se atiende en segundo plano (ERR-05)
builder.Services.AddSingleton<ColaRecuperacion>();
builder.Services.AddHostedService<ProcesadorRecuperacion>();

// Los avisos al cliente tambien salen en segundo plano, despues de confirmar en la base (DEC-L-13)
builder.Services.AddSingleton<PlantillasCorreo>();
builder.Services.AddSingleton<ColaCorreo>();
builder.Services.AddHostedService<ProcesadorCorreo>();

builder.Services.AddScoped<IDireccionRepositorio, DireccionRepositorio>();
builder.Services.AddScoped<IDireccionServicio, DireccionServicio>();

builder.Services.AddSingleton<IRegistroErrores, RegistroErrores>();
builder.Services.AddScoped<IDiagnosticoRepositorio, DiagnosticoRepositorio>();
builder.Services.AddScoped<IDiagnosticoServicio, DiagnosticoServicio>();

builder.Services.AddScoped<ICategoriaRepositorio, CategoriaRepositorio>();
builder.Services.AddScoped<ICategoriaServicio, CategoriaServicio>();

builder.Services.AddScoped<IProductoRepositorio, ProductoRepositorio>();
builder.Services.AddScoped<IProductoServicio, ProductoServicio>();

// Favoritos: controlador API -> servicio -> repositorio -> SQL Server.
builder.Services.AddScoped<IFavoritoRepositorio, FavoritoRepositorio>();
builder.Services.AddScoped<IFavoritoServicio, FavoritoServicio>();

// BT-09: Catalogo de metodos de pago.
builder.Services.AddScoped<IMetodoPagoRepositorio, MetodoPagoRepositorio>();
builder.Services.AddScoped<IMetodoPagoServicio, MetodoPagoServicio>();

// Pedidos (BT-10): controlador API -> servicio -> repositorio -> SQL Server.
builder.Services.AddScoped<IPedidoRepositorio, PedidoRepositorio>();
builder.Services.AddScoped<IPedidoServicio, PedidoServicio>();

// Pagos (BT-12): controlador API -> servicio -> repositorio -> SQL Server.
builder.Services.AddScoped<IPagoRepositorio, PagoRepositorio>();
builder.Services.AddScoped<IPagoServicio, PagoServicio>();


// Carrito de compras (BT-08): controlador API -> servicio -> repositorio -> SQL Server.
builder.Services.AddScoped<ICarritoRepositorio, CarritoRepositorio>();
builder.Services.AddScoped<ICarritoServicio, CarritoServicio>();

// Tablero y reportes (BT-13).
builder.Services.AddScoped<ITableroRepositorio, TableroRepositorio>();
builder.Services.AddScoped<ITableroServicio, TableroServicio>();
builder.Services.AddScoped<IReporteRepositorio, ReporteRepositorio>();
builder.Services.AddScoped<IReporteServicio, ReporteServicio>();

builder.Services.AddControllers(opciones =>
    {
        // un parametro mal formado (anio=abc) tambien se explica en espanol
        var mensajes = opciones.ModelBindingMessageProvider;
        mensajes.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"El valor '{valor}' no es válido para {campo}.");
        mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
        mensajes.SetUnknownValueIsInvalidAccessor(campo => $"El valor indicado para {campo} no es válido.");
        mensajes.SetValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
        mensajes.SetValueMustNotBeNullAccessor(valor => "Falta un valor obligatorio.");
    })
    .ConfigureApiBehaviorOptions(opciones =>
    {
        // un 400 de validacion tiene la misma forma que uno de negocio: { mensaje }
        opciones.InvalidModelStateResponseFactory = contexto =>
        {
            var mensaje = contexto.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
                ?? "Los datos enviados no son válidos.";
            return new BadRequestObjectResult(new RespuestaMensajeDto { Mensaje = mensaje });
        };
    });
builder.Services.AddOpenApi();

var app = builder.Build();

// Sin cuenta de envio solo se tolera en desarrollo: en otro entorno es un error de arranque
if (!app.Environment.IsDevelopment()
    && !app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpcionesCorreo>>().Value.EstaConfigurado)
{
    throw new InvalidOperationException("Falta configurar la seccion Correo. Ver CONTRATO_API.md, seccion 5.");
}

// La cultura de la maquina no decide como se leen los numeros. En una con es-CR,
// [Range(typeof(decimal), "0", "99999999.99")] no podia leer su propio limite y
// todo PUT de producto daba 500. Sin proveedores, nadie la cambia por peticion
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    SupportedCultures = [CultureInfo.InvariantCulture],
    SupportedUICultures = [CultureInfo.InvariantCulture],
    RequestCultureProviders = [],
});

app.UseMiddleware<MiddlewareErrores>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();