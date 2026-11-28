using CheckInEventos.Api.Datos;
using CheckInEventos.Api.Endpoints;
using CheckInEventos.Api.Hubs;
using CheckInEventos.Api.Modelos;
using CheckInEventos.Api.Servicios;
using CheckInEventos.Api.Servicios.Prediccion;
using Microsoft.AspNetCore.OData;
using Microsoft.EntityFrameworkCore;
using Microsoft.OData.ModelBuilder;

var builder = WebApplication.CreateBuilder(args);

// ---- Base de datos: SQLite en archivo (los datos sobreviven a reinicios) ----
builder.Services.AddDbContext<CheckInContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("CheckIn")));

// ---- OData: entidades que se pueden consultar con $filter, $expand, etc. ----
var odata = new ODataConventionModelBuilder();
odata.EntitySet<Evento>("Eventos");
odata.EntitySet<Asistente>("Asistentes");
odata.EntitySet<Registro>("Registros");

builder.Services.AddControllers().AddOData(options => options
    .Select().Filter().Expand().OrderBy().Count().SetMaxTop(200)
    .AddRouteComponents("odata", odata.GetEdmModel()));

// ---- Tiempo real ----
builder.Services.AddSignalR();
builder.Services.AddScoped<ICheckInNotificador, SignalRCheckInNotificador>();

// ---- Lógica de negocio ----
builder.Services.AddScoped<CheckInService>();

// ---- Componente de IA (la clave se lee de user-secrets o variables de entorno) ----
builder.Services.Configure<OpenRouterOptions>(builder.Configuration.GetSection("OpenRouter"));
builder.Services.AddSingleton<PrediccionLocal>();
builder.Services.AddHttpClient<PrediccionOpenRouter>((sp, http) =>
{
    var config = builder.Configuration.GetSection("OpenRouter").Get<OpenRouterOptions>() ?? new();
    http.BaseAddress = new Uri(config.BaseUrl);
    http.Timeout = TimeSpan.FromSeconds(20);
});
builder.Services.AddScoped<PrediccionService>();

builder.Services.AddProblemDetails();

// Un JSON mal formado es error del cliente (400), no del servidor (500)
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

var app = builder.Build();

// Crea la BD y carga los datos de ejemplo la primera vez
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CheckInContext>();
    db.Database.EnsureCreated();
    DatosIniciales.Cargar(db, DateTime.Now);
}

app.UseExceptionHandler();

app.MapControllers();
app.MapHub<CheckInHub>(CheckInHub.Ruta);
app.MapApiEndpoints();

app.MapGet("/", () => Results.Redirect("/odata/Eventos?$orderby=FechaInicio desc"));

app.Run();

// Permite a las pruebas de integración referenciar el programa
public partial class Program;
