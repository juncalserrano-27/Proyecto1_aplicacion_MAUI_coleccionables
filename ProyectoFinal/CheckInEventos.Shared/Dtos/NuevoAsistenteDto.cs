using System.ComponentModel.DataAnnotations;

namespace CheckInEventos.Shared.Dtos;

// Registro de un alumno nuevo desde la app (las mismas reglas en la app y en la API)
public class NuevoAsistenteDto
{
    public static readonly string[] Carreras =
        ["Ing. en Software", "Diseño Gráfico", "Administración", "Medicina", "Psicología", "Derecho", "Otra"];

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 80 caracteres")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La matrícula es obligatoria")]
    [RegularExpression("^[A-Za-z]{2}[0-9]{7}$", ErrorMessage = "Formato: 2 letras y 7 números (ej. UM2023045)")]
    public string Matricula { get; set; } = string.Empty;

    [Required(ErrorMessage = "Elige tu carrera")]
    [StringLength(60)]
    public string Carrera { get; set; } = string.Empty;
}
