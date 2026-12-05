using LEN_Web.Utilidades;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        // el JWT viaja dentro de esta cookie, asi que JavaScript no lo puede leer (RQNF-SEC-004)
        opciones.Cookie.Name = "LEN.Sesion";
        opciones.Cookie.HttpOnly = true;
        opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        opciones.Cookie.SameSite = SameSiteMode.Strict;
        opciones.SlidingExpiration = false;
        opciones.LoginPath = "/Acceso/IniciarSesion";
        // un 403 de verdad: lo recoge UseStatusCodePagesWithReExecute y pinta la pantalla
        opciones.Events.OnRedirectToAccessDenied = contexto =>
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// acceso denegado por defecto: lo publico se marca a mano con [AllowAnonymous]
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<IClienteApi, ClienteApi>(cliente =>
{
    var url = builder.Configuration["Valores:UrlAPI"]
        ?? throw new InvalidOperationException("Falta Valores:UrlAPI en la configuracion.");
    // sin la barra final, las rutas relativas pisarian el ultimo segmento
    cliente.BaseAddress = new Uri(url.EndsWith('/') ? url : url + "/");
    cliente.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// El navegador manda los decimales con punto (9800.00) sin importar el idioma. Con la
// cultura de una maquina es-CR el enlace de modelo los leia como invalidos y el precio
// llegaba vacio. Las vistas que necesitan es-CR para fechas ya la crean a mano
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    SupportedCultures = [CultureInfo.InvariantCulture],
    SupportedUICultures = [CultureInfo.InvariantCulture],
    RequestCultureProviders = [],
});

app.UseStatusCodePagesWithReExecute("/Home/Estado/{0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseMiddleware<MiddlewareContrasenaTemporal>();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


// Una ruta que no existe no tiene endpoint, y sin esto la politica de respaldo manda al
// login en vez de pintar el 404 (HU-CMP-004)
app.MapFallbackToController("{*ruta}", "NoEncontrado", "Home");

app.Run();
