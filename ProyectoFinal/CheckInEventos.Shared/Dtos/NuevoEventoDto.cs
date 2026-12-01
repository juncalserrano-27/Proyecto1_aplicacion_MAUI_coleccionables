using System.ComponentModel.DataAnnotations;

namespace CheckInEventos.Shared.Dtos;

// Formulario de alta de evento.
// Las MISMAS reglas las usa el EditForm de la app y la API al recibir el POST,
// así no se puede saltar la validación mandando la petición a mano.
public class NuevoEventoDto : IValidatableObject
{
    public static readonly string[] TiposPermitidos = ["Conferencia", "Taller", "Feria de empleo", "Académico"];

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 80 caracteres")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Elige el tipo de evento")]
    public string Tipo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La fecha es obligatoria")]
    public DateTime FechaInicio { get; set; } = DateTime.Today.AddDays(1).AddHours(10);

    [Range(15, 600, ErrorMessage = "La duración debe estar entre 15 y 600 minutos")]
    public int DuracionMinutos { get; set; } = 120;

    [Required(ErrorMessage = "El lugar es obligatorio")]
    [StringLength(100, ErrorMessage = "El lugar no puede pasar de 100 caracteres")]
    public string Lugar { get; set; } = string.Empty;

    [Range(1, 5000, ErrorMessage = "La capacidad debe estar entre 1 y 5,000")]
    public int Capacidad { get; set; } = 50;

    [Range(0, 10000, ErrorMessage = "Los inscritos deben estar entre 0 y 10,000")]
    public int Inscritos { get; set; }

    [Range(-90, 90, ErrorMessage = "Latitud inválida")]
    public double Latitud { get; set; }

    [Range(-180, 180, ErrorMessage = "Longitud inválida")]
    public double Longitud { get; set; }

    [Range(20, 2000, ErrorMessage = "El radio debe estar entre 20 y 2,000 metros")]
    public int RadioMetros { get; set; } = 150;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(Tipo) && !TiposPermitidos.Contains(Tipo))
            yield return new ValidationResult("Tipo de evento no válido", [nameof(Tipo)]);

        if (FechaInicio < DateTime.Now.AddHours(-1))
            yield return new ValidationResult("La fecha no puede estar en el pasado", [nameof(FechaInicio)]);

        if (Latitud == 0 && Longitud == 0)
            yield return new ValidationResult("Registra la ubicación del evento con el GPS", [nameof(Latitud)]);
    }
}
