using System.ComponentModel.DataAnnotations;

namespace CheckInEventos.Shared.Dtos;

// Lo que manda la app al escanear el QR
public class CheckInRequest
{
    [Required]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Matricula { get; set; } = string.Empty;

    [Range(-90, 90)]
    public double Latitud { get; set; }

    [Range(-180, 180)]
    public double Longitud { get; set; }

    // Precisión que reporta el GPS del teléfono, en metros
    public double? PrecisionMetros { get; set; }
}

public class CheckInResponse
{
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public string? EventoNombre { get; set; }
    public int? EventoId { get; set; }
    public double? DistanciaMetros { get; set; }
    public DateTime? Timestamp { get; set; }
}

// Resultado del componente de IA: predicción de asistencia (no-shows)
public class PrediccionDto
{
    public int EventoId { get; set; }
    public int Inscritos { get; set; }
    public int Capacidad { get; set; }
    public int AsistenciaEsperada { get; set; }
    public double TasaAsistencia { get; set; }       // 0.0 a 1.0
    public string Riesgo { get; set; } = "Bajo";     // Bajo | Medio | Alto
    public bool SuperaCapacidad => AsistenciaEsperada > Capacidad;
    public string Explicacion { get; set; } = string.Empty;
    public int EventosAnalizados { get; set; }
    public string Fuente { get; set; } = string.Empty;  // "IA (modelo)" o "Modelo local"
}
