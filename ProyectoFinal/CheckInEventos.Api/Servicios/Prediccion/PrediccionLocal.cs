using CheckInEventos.Shared.Dtos;

namespace CheckInEventos.Api.Servicios.Prediccion;

// Un evento pasado: cuántos se inscribieron y cuántos llegaron de verdad
public record HistorialEvento(string Tipo, DayOfWeek Dia, int Inscritos, int Asistentes);

// Datos del evento a predecir
public record EventoAPredecir(int Id, string Tipo, DayOfWeek Dia, int Inscritos, int Capacidad);

// Modelo estadístico simple (sin internet): promedio ponderado de la tasa de asistencia.
// - Eventos del mismo tipo Y mismo día de la semana pesan doble.
// - Si no hay del mismo tipo, usa todos los eventos.
// Se usa cuando no hay clave de OpenRouter o la IA no responde (mock funcional).
public class PrediccionLocal
{
    public const double TasaPorDefecto = 0.75;

    public PrediccionDto Predecir(EventoAPredecir evento, IReadOnlyList<HistorialEvento> historial)
    {
        var mismosTipo = historial.Where(h => h.Tipo == evento.Tipo && h.Inscritos > 0).ToList();
        var muestra = mismosTipo.Count > 0 ? mismosTipo : historial.Where(h => h.Inscritos > 0).ToList();

        double tasa;
        if (muestra.Count == 0)
        {
            tasa = TasaPorDefecto;
        }
        else
        {
            double Peso(HistorialEvento h) => h.Dia == evento.Dia ? 2 : 1;
            tasa = muestra.Sum(h => Peso(h) * h.Asistentes) / muestra.Sum(h => Peso(h) * h.Inscritos);
        }

        tasa = Math.Clamp(tasa, 0, 1);
        var esperada = (int)Math.Round(evento.Inscritos * tasa);

        return new PrediccionDto
        {
            EventoId = evento.Id,
            Inscritos = evento.Inscritos,
            Capacidad = evento.Capacidad,
            AsistenciaEsperada = esperada,
            TasaAsistencia = Math.Round(tasa, 3),
            Riesgo = CalcularRiesgo(esperada, evento.Capacidad),
            EventosAnalizados = muestra.Count,
            Explicacion = muestra.Count == 0
                ? $"Sin historial: se asume que llega el {TasaPorDefecto:P0} de los inscritos."
                : $"En {muestra.Count} eventos de tipo {(mismosTipo.Count > 0 ? evento.Tipo : "variado")} llegó en promedio el {tasa:P0} de los inscritos. " +
                  $"Con {evento.Inscritos} inscritos se esperan unas {esperada} personas para {evento.Capacidad} lugares.",
            Fuente = "Modelo local"
        };
    }

    // Alto: se espera más gente que lugares. Medio: arriba del 90 %.
    public static string CalcularRiesgo(int esperada, int capacidad) =>
        esperada > capacidad ? "Alto"
        : esperada > capacidad * 0.9 ? "Medio"
        : "Bajo";
}
