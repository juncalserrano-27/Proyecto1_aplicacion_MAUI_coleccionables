using CheckInEventos.Api.Datos;
using CheckInEventos.Api.Modelos;
using CheckInEventos.Api.Servicios;
using CheckInEventos.Shared.Dtos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CheckInEventos.Tests;

// Pruebas de las reglas del check-in con una base SQLite en memoria (real, no simulada)
public sealed class CheckInServiceTests : IDisposable
{
    private const double Lat = 19.0414;
    private const double Lon = -98.2063;
    private const string Codigo = "ABCD2345";

    private readonly SqliteConnection conexion;
    private readonly CheckInContext db;
    private readonly NotificadorFalso notificador = new();
    private readonly CheckInService servicio;
    private readonly DateTime ahora = new(2026, 11, 27, 10, 0, 0);

    public CheckInServiceTests()
    {
        conexion = new SqliteConnection("DataSource=:memory:");
        conexion.Open();
        db = new CheckInContext(new DbContextOptionsBuilder<CheckInContext>().UseSqlite(conexion).Options);
        db.Database.EnsureCreated();

        db.Asistentes.Add(new Asistente { Nombre = "Ana López", Matricula = "UM2022001", Carrera = "Software" });
        db.Eventos.Add(new Evento
        {
            Nombre = "Taller de MAUI",
            Tipo = "Taller",
            FechaInicio = ahora.AddMinutes(-10),
            FechaFin = ahora.AddHours(2),
            Lugar = "Lab 3",
            Capacidad = 30,
            Inscritos = 25,
            Latitud = Lat,
            Longitud = Lon,
            RadioMetros = 150,
            CodigoAcceso = Codigo
        });
        db.SaveChanges();

        servicio = new CheckInService(db, notificador, NullLogger<CheckInService>.Instance);
    }

    private static CheckInRequest Solicitud(double lat = Lat, double lon = Lon, string codigo = Codigo, string matricula = "UM2022001")
        => new() { Codigo = codigo, Matricula = matricula, Latitud = lat, Longitud = lon, PrecisionMetros = 10 };

    [Fact]
    public async Task Registra_al_asistente_que_esta_en_el_lugar()
    {
        var resultado = await servicio.RegistrarAsync(Solicitud(lat: Lat + 0.0002), ahora);

        Assert.True(resultado.Exito);
        Assert.Equal(1, await db.Registros.CountAsync());
        Assert.Single(notificador.Enviados);
    }

    [Fact]
    public async Task Acepta_el_contenido_completo_del_qr()
    {
        var resultado = await servicio.RegistrarAsync(Solicitud(codigo: "UNIEVENTOS:CHECKIN:" + Codigo), ahora);
        Assert.True(resultado.Exito);
    }

    [Fact]
    public async Task Rechaza_si_esta_lejos_del_evento()
    {
        var resultado = await servicio.RegistrarAsync(Solicitud(lat: Lat + 0.01), ahora);   // ~1.1 km

        Assert.False(resultado.Exito);
        Assert.Contains("m del evento", resultado.Mensaje);
        Assert.Empty(notificador.Enviados);
    }

    [Fact]
    public async Task No_permite_registrarse_dos_veces()
    {
        await servicio.RegistrarAsync(Solicitud(), ahora);
        var segundo = await servicio.RegistrarAsync(Solicitud(), ahora.AddMinutes(5));

        Assert.False(segundo.Exito);
        Assert.Equal(1, await db.Registros.CountAsync());
    }

    [Fact]
    public async Task Rechaza_un_codigo_de_otro_evento()
    {
        var resultado = await servicio.RegistrarAsync(Solicitud(codigo: "ZZZZ2345"), ahora);
        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task Rechaza_una_matricula_no_registrada()
    {
        var resultado = await servicio.RegistrarAsync(Solicitud(matricula: "UM9999999"), ahora);
        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task No_abre_el_check_in_antes_de_tiempo()
    {
        var resultado = await servicio.RegistrarAsync(Solicitud(), ahora.AddHours(-2));
        Assert.False(resultado.Exito);
        Assert.Contains("abre", resultado.Mensaje);
    }

    [Fact]
    public async Task Rechaza_cuando_el_evento_ya_termino()
    {
        var resultado = await servicio.RegistrarAsync(Solicitud(), ahora.AddHours(3));
        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task Rechaza_cuando_se_llena_el_cupo()
    {
        var evento = await db.Eventos.SingleAsync();
        evento.Capacidad = 0;
        await db.SaveChangesAsync();

        var resultado = await servicio.RegistrarAsync(Solicitud(), ahora);
        Assert.False(resultado.Exito);
        Assert.Contains("capacidad", resultado.Mensaje);
    }

    public void Dispose()
    {
        db.Dispose();
        conexion.Dispose();
    }

    private sealed class NotificadorFalso : ICheckInNotificador
    {
        public List<RegistroDto> Enviados { get; } = new();

        public Task NotificarAsync(int eventoId, RegistroDto registro)
        {
            Enviados.Add(registro);
            return Task.CompletedTask;
        }
    }
}
