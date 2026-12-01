using CheckInEventos.Api.Datos;
using CheckInEventos.Shared.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CheckInEventos.Api.Servicios.Prediccion;

// Orquesta el componente de IA:
// 1) arma el historial real desde la BD (eventos pasados + sus check-ins)
// 2) si hay clave de OpenRouter, le pregunta al LLM
// 3) si no hay clave o la IA falla, usa el modelo local
public class PrediccionService(
    CheckInContext db,
    PrediccionLocal local,
    PrediccionOpenRouter ia,
    IOptions<OpenRouterOptions> opciones,
    ILogger<PrediccionService> logger)
{
    public async Task<PrediccionDto?> PredecirAsync(int eventoId, DateTime ahora, CancellationToken ct = default)
    {
        var evento = await db.Eventos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventoId, ct);
        if (evento is null)
            return null;

        var pasados = await db.Eventos.AsNoTracking()
            .Where(e => e.FechaFin < ahora && e.Inscritos > 0 && e.Id != eventoId)
            .Select(e => new { e.Tipo, e.FechaInicio, e.Inscritos, Asistentes = e.Registros.Count })
            .ToListAsync(ct);

        var historial = pasados
            .Select(e => new HistorialEvento(e.Tipo, e.FechaInicio.DayOfWeek, e.Inscritos, e.Asistentes))
            .ToList();

        var objetivo = new EventoAPredecir(evento.Id, evento.Tipo, evento.FechaInicio.DayOfWeek, evento.Inscritos, evento.Capacidad);

        if (!opciones.Value.Configurado)
            return local.Predecir(objetivo, historial);

        try
        {
            return await ia.PredecirAsync(objetivo, historial, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "La IA no respondió; se usa el modelo local");
            var respaldo = local.Predecir(objetivo, historial);
            respaldo.Fuente = "Modelo local (la IA no respondió)";
            return respaldo;
        }
    }
}
