using System.ComponentModel.DataAnnotations;
using CheckInEventos.Api.Datos;
using CheckInEventos.Api.Modelos;
using CheckInEventos.Api.Servicios;
using CheckInEventos.Api.Servicios.Prediccion;
using CheckInEventos.Shared.Dominio;
using CheckInEventos.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CheckInEventos.Api.Endpoints;

// Operaciones de escritura y de negocio (Minimal APIs).
// Las lecturas con filtros van por OData (/odata/...).
public static class ApiEndpoints
{
    public static void MapApiEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        // Crear evento: valida con las mismas reglas del formulario de la app
        api.MapPost("/eventos", async (NuevoEventoDto nuevo, CheckInContext db, CancellationToken ct) =>
        {
            if (!EsValido(nuevo, out var errores))
                return Results.ValidationProblem(errores);

            var evento = new Evento
            {
                Nombre = nuevo.Nombre.Trim(),
                Tipo = nuevo.Tipo,
                FechaInicio = nuevo.FechaInicio,
                FechaFin = nuevo.FechaInicio.AddMinutes(nuevo.DuracionMinutos),
                Lugar = nuevo.Lugar.Trim(),
                Capacidad = nuevo.Capacidad,
                Inscritos = nuevo.Inscritos,
                Latitud = nuevo.Latitud,
                Longitud = nuevo.Longitud,
                RadioMetros = nuevo.RadioMetros,
                CodigoAcceso = await CodigoUnicoAsync(db, ct)
            };

            db.Eventos.Add(evento);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/odata/Eventos({evento.Id})", Mapeo.AEventoDto(evento));
        });

        // Registro de un alumno nuevo (la matrícula no se puede repetir)
        api.MapPost("/asistentes", async (NuevoAsistenteDto nuevo, CheckInContext db, CancellationToken ct) =>
        {
            if (!EsValido(nuevo, out var errores))
                return Results.ValidationProblem(errores);

            var matricula = nuevo.Matricula.Trim().ToUpperInvariant();
            if (await db.Asistentes.AnyAsync(a => a.Matricula == matricula, ct))
                return Results.Problem("Esa matrícula ya está registrada. Usa 'Ya estoy registrado'.", statusCode: StatusCodes.Status409Conflict);

            var asistente = new Asistente
            {
                Nombre = nuevo.Nombre.Trim(),
                Matricula = matricula,
                Carrera = nuevo.Carrera
            };
            db.Asistentes.Add(asistente);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/odata/Asistentes({asistente.Id})", Mapeo.AAsistenteDto(asistente));
        });

        // Check-in al escanear el QR
        api.MapPost("/checkin", async (CheckInRequest solicitud, CheckInService servicio, CancellationToken ct) =>
        {
            if (!EsValido(solicitud, out var errores))
                return Results.ValidationProblem(errores);

            var resultado = await servicio.RegistrarAsync(solicitud, DateTime.Now, ct);
            return resultado.Exito ? Results.Ok(resultado) : Results.UnprocessableEntity(resultado);
        });

        // Componente de IA: predicción de asistencia / no-shows
        api.MapGet("/eventos/{id:int}/prediccion", async (int id, PrediccionService prediccion, CancellationToken ct) =>
        {
            var resultado = await prediccion.PredecirAsync(id, DateTime.Now, ct);
            return resultado is null ? Results.NotFound() : Results.Ok(resultado);
        });
    }

    private static bool EsValido(object modelo, out Dictionary<string, string[]> errores)
    {
        var resultados = new List<ValidationResult>();
        var valido = Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);

        errores = resultados
            .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : [""]).Select(m => (Campo: m, r.ErrorMessage)))
            .GroupBy(x => x.Campo)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage ?? "Dato inválido").ToArray());

        return valido;
    }

    private static async Task<string> CodigoUnicoAsync(CheckInContext db, CancellationToken ct)
    {
        string codigo;
        do
        {
            codigo = CodigoQr.GenerarCodigo();
        } while (await db.Eventos.AnyAsync(e => e.CodigoAcceso == codigo, ct));
        return codigo;
    }
}
