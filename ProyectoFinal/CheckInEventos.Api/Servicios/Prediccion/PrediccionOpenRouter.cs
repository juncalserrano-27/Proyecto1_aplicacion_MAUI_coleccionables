using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CheckInEventos.Shared.Dtos;
using Microsoft.Extensions.Options;

namespace CheckInEventos.Api.Servicios.Prediccion;

public class OpenRouterOptions
{
    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1/";
    public string Modelo { get; set; } = "openai/gpt-4o-mini";
    public string ApiKey { get; set; } = string.Empty;

    public bool Configurado => !string.IsNullOrWhiteSpace(ApiKey);
}

// Predicción con un LLM a través de OpenRouter (API compatible con OpenAI /chat/completions).
// El modelo recibe el historial y el evento, y responde SOLO un JSON con la predicción.
public class PrediccionOpenRouter(HttpClient http, IOptions<OpenRouterOptions> opciones)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private const string PromptSistema = """
        Eres un analista de asistencia a eventos universitarios.
        Recibes el historial de eventos pasados (tipo, día de la semana, inscritos y asistentes reales)
        y un evento nuevo. Estima cuántos inscritos llegarán realmente (no-shows).
        Considera sobre todo los eventos del mismo tipo y del mismo día de la semana.
        Responde SOLO un objeto JSON válido, sin texto extra, con este esquema:
        {"asistenciaEsperada": entero, "tasaAsistencia": número entre 0 y 1,
         "riesgo": "Bajo" | "Medio" | "Alto", "explicacion": "máximo 2 oraciones en español"}
        Riesgo "Alto" si asistenciaEsperada > capacidad, "Medio" si es mayor al 90% de la capacidad, si no "Bajo".
        """;

    public async Task<PrediccionDto> PredecirAsync(EventoAPredecir evento, IReadOnlyList<HistorialEvento> historial, CancellationToken ct)
    {
        var config = opciones.Value;

        // Datos que se mandan al modelo (sin nombres ni matrículas: solo números agregados)
        var datos = new
        {
            eventoNuevo = new { evento.Tipo, diaSemana = evento.Dia.ToString(), evento.Inscritos, evento.Capacidad },
            historial = historial.Select(h => new { h.Tipo, diaSemana = h.Dia.ToString(), h.Inscritos, h.Asistentes })
        };

        var solicitud = new
        {
            model = config.Modelo,
            temperature = 0.2,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = PromptSistema },
                new { role = "user", content = JsonSerializer.Serialize(datos, Json) }
            }
        };

        using var mensaje = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(solicitud, options: Json)
        };
        mensaje.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.ApiKey);
        mensaje.Headers.Add("X-Title", "CheckIn Eventos UMAD");

        using var respuesta = await http.SendAsync(mensaje, ct);
        respuesta.EnsureSuccessStatusCode();

        var completado = await respuesta.Content.ReadFromJsonAsync<ChatResponse>(Json, ct)
            ?? throw new InvalidOperationException("Respuesta vacía del modelo");
        var contenido = completado.Choices.FirstOrDefault()?.Message?.Content
            ?? throw new InvalidOperationException("El modelo no devolvió contenido");

        var ia = JsonSerializer.Deserialize<RespuestaIa>(LimpiarJson(contenido), Json)
            ?? throw new InvalidOperationException("JSON de la IA inválido");

        // Nunca se confía ciegamente en el modelo: se acotan los valores
        var esperada = Math.Clamp(ia.AsistenciaEsperada, 0, evento.Inscritos);
        return new PrediccionDto
        {
            EventoId = evento.Id,
            Inscritos = evento.Inscritos,
            Capacidad = evento.Capacidad,
            AsistenciaEsperada = esperada,
            TasaAsistencia = Math.Round(Math.Clamp(ia.TasaAsistencia, 0, 1), 3),
            Riesgo = PrediccionLocal.CalcularRiesgo(esperada, evento.Capacidad),
            Explicacion = ia.Explicacion,
            EventosAnalizados = historial.Count,
            Fuente = $"IA ({config.Modelo} vía OpenRouter)"
        };
    }

    // Algunos modelos envuelven el JSON en ```json ... ```
    private static string LimpiarJson(string texto)
    {
        var inicio = texto.IndexOf('{');
        var fin = texto.LastIndexOf('}');
        return inicio >= 0 && fin > inicio ? texto[inicio..(fin + 1)] : texto;
    }

    private record ChatResponse(List<Choice> Choices);
    private record Choice(ChatMessage? Message);
    private record ChatMessage(string? Content);

    private record RespuestaIa(
        [property: JsonPropertyName("asistenciaEsperada")] int AsistenciaEsperada,
        [property: JsonPropertyName("tasaAsistencia")] double TasaAsistencia,
        [property: JsonPropertyName("riesgo")] string Riesgo,
        [property: JsonPropertyName("explicacion")] string Explicacion);
}
