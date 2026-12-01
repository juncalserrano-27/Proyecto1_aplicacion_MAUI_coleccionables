namespace CheckInEventos.Shared.Dtos;

// Molde del JSON de /odata/Eventos (con $expand=Registros)
public class EventoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Lugar { get; set; } = string.Empty;
    public int Capacidad { get; set; }
    public int Inscritos { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public int RadioMetros { get; set; }
    public string CodigoAcceso { get; set; } = string.Empty;

    // Entidad relacionada: los check-ins del evento
    public List<RegistroDto> Registros { get; set; } = new();

    // ---- Propiedades calculadas ----
    public int Asistentes => Registros.Count;

    public int PorcentajeOcupacion => Capacidad == 0 ? 0 : (int)Math.Round(Asistentes * 100.0 / Capacidad);

    public EstadoEvento Estado => EstadoSegun(DateTime.Now);

    public EstadoEvento EstadoSegun(DateTime ahora) =>
        ahora < FechaInicio.AddMinutes(-30) ? EstadoEvento.Proximo
        : ahora > FechaFin ? EstadoEvento.Finalizado
        : EstadoEvento.EnCurso;
}

public enum EstadoEvento
{
    Proximo,
    EnCurso,
    Finalizado
}
