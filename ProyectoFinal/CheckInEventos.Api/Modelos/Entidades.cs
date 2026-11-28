namespace CheckInEventos.Api.Modelos;

// Evento universitario (conferencia, taller, feria de empleo...)
public class Evento
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Lugar { get; set; } = string.Empty;
    public int Capacidad { get; set; }

    // Personas que se inscribieron antes del evento (base para predecir no-shows)
    public int Inscritos { get; set; }

    // Ubicación del evento y radio permitido para hacer check-in
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public int RadioMetros { get; set; }

    // Código único que va dentro del QR
    public string CodigoAcceso { get; set; } = string.Empty;

    // Navigation Property: un evento tiene muchos registros
    public List<Registro> Registros { get; set; } = new();
}

// Alumno que asiste a eventos
public class Asistente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Matricula { get; set; } = string.Empty;
    public string Carrera { get; set; } = string.Empty;

    public List<Registro> Registros { get; set; } = new();
}

// Check-in: une a un Asistente con un Evento, con hora y coordenadas
public class Registro
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public double DistanciaMetros { get; set; }

    public int EventoId { get; set; }
    public Evento? Evento { get; set; }

    public int AsistenteId { get; set; }
    public Asistente? Asistente { get; set; }
}
