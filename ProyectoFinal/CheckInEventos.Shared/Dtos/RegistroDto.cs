namespace CheckInEventos.Shared.Dtos;

// Un check-in: quién llegó, a qué evento, cuándo y desde dónde
public class RegistroDto
{
    public int Id { get; set; }
    public int EventoId { get; set; }
    public int AsistenteId { get; set; }
    public DateTime Timestamp { get; set; }
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public double DistanciaMetros { get; set; }

    public AsistenteDto? Asistente { get; set; }
}

public class AsistenteDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Matricula { get; set; } = string.Empty;
    public string Carrera { get; set; } = string.Empty;
}

// Wrapper genérico: las colecciones OData llegan dentro de "value"
public class ODataResponse<T>
{
    [System.Text.Json.Serialization.JsonPropertyName("@odata.count")]
    public int? Count { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("value")]
    public List<T> Value { get; set; } = new();
}
