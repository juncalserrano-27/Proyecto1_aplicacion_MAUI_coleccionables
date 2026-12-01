using System.Net.Http.Json;
using System.Text.Json;
using CheckInEventos.Shared.Dtos;

namespace CheckInEventos.Movil.Servicios;

// Resultado de una llamada: o trae el valor, o trae el mensaje de error para mostrarlo
public record Resultado<T>(T? Valor, string? Error)
{
    public bool Ok => Error is null;
    public static Resultado<T> Exito(T valor) => new(valor, null);
    public static Resultado<T> Falla(string error) => new(default, error);
}

// Cliente tipado del backend (registrado con AddHttpClient<EventosApiClient>).
// Lecturas por OData (/odata/...), escrituras por la API (/api/...).
public class EventosApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // GET /odata/Eventos?$expand=Registros($select=Id)&$orderby=FechaInicio desc[&$filter=...]
    public async Task<Resultado<List<EventoDto>>> ObtenerEventosAsync(string? busqueda = null, CancellationToken ct = default)
    {
        var url = "odata/Eventos?$expand=Registros($select=Id)&$orderby=FechaInicio desc";
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var texto = busqueda.Trim().ToLowerInvariant().Replace("'", "''");
            url += "&$filter=" + Uri.EscapeDataString($"contains(tolower(Nombre),'{texto}') or contains(tolower(Lugar),'{texto}')");
        }

        return await LeerAsync(async () =>
            (await http.GetFromJsonAsync<ODataResponse<EventoDto>>(url, Json, ct))?.Value ?? new List<EventoDto>());
    }

    // GET /odata/Eventos(5)?$expand=Registros($expand=Asistente;$orderby=Timestamp desc)
    public Task<Resultado<EventoDto>> ObtenerEventoAsync(int id, CancellationToken ct = default)
        => LeerAsync(async () =>
            await http.GetFromJsonAsync<EventoDto>(
                $"odata/Eventos({id})?$expand=Registros($expand=Asistente;$orderby=Timestamp desc)", Json, ct)
            ?? throw new HttpRequestException("Evento no encontrado", null, System.Net.HttpStatusCode.NotFound));

    // GET /odata/Asistentes?$filter=Matricula eq 'UM2022001'
    public async Task<Resultado<AsistenteDto?>> BuscarAsistenteAsync(string matricula, CancellationToken ct = default)
    {
        var valor = matricula.Trim().ToUpperInvariant().Replace("'", "''");
        var url = "odata/Asistentes?$filter=" + Uri.EscapeDataString($"Matricula eq '{valor}'");
        return await LeerAsync(async () =>
            (await http.GetFromJsonAsync<ODataResponse<AsistenteDto>>(url, Json, ct))?.Value.FirstOrDefault());
    }

    // POST /api/eventos
    public async Task<Resultado<EventoDto>> CrearEventoAsync(NuevoEventoDto nuevo, CancellationToken ct = default)
    {
        try
        {
            var respuesta = await http.PostAsJsonAsync("api/eventos", nuevo, Json, ct);
            if (respuesta.IsSuccessStatusCode)
                return Resultado<EventoDto>.Exito((await respuesta.Content.ReadFromJsonAsync<EventoDto>(Json, ct))!);

            // 400: la API manda los errores de validación por campo (ValidationProblem)
            var problema = await respuesta.Content.ReadFromJsonAsync<ProblemaValidacion>(Json, ct);
            var mensajes = problema?.Errors?.SelectMany(e => e.Value) ?? [];
            return Resultado<EventoDto>.Falla(mensajes.Any() ? string.Join(" ", mensajes) : $"El servidor rechazó el evento ({(int)respuesta.StatusCode}).");
        }
        catch (Exception ex)
        {
            return Resultado<EventoDto>.Falla(MensajeDeError(ex));
        }
    }

    // POST /api/asistentes  (registro de un alumno nuevo; 409 si la matrícula ya existe)
    public async Task<Resultado<AsistenteDto>> RegistrarAsistenteAsync(NuevoAsistenteDto nuevo, CancellationToken ct = default)
    {
        try
        {
            var respuesta = await http.PostAsJsonAsync("api/asistentes", nuevo, Json, ct);
            if (respuesta.IsSuccessStatusCode)
                return Resultado<AsistenteDto>.Exito((await respuesta.Content.ReadFromJsonAsync<AsistenteDto>(Json, ct))!);

            var problema = await respuesta.Content.ReadFromJsonAsync<ProblemaValidacion>(Json, ct);
            var mensajes = problema?.Errors?.SelectMany(e => e.Value).ToList() ?? [];
            if (mensajes.Count == 0 && !string.IsNullOrEmpty(problema?.Detail))
                mensajes.Add(problema.Detail);
            return Resultado<AsistenteDto>.Falla(mensajes.Count > 0 ? string.Join(" ", mensajes) : $"No se pudo registrar ({(int)respuesta.StatusCode}).");
        }
        catch (Exception ex)
        {
            return Resultado<AsistenteDto>.Falla(MensajeDeError(ex));
        }
    }

    // POST /api/checkin  (200 = registrado, 422 = rechazado con motivo)
    public async Task<Resultado<CheckInResponse>> CheckInAsync(CheckInRequest solicitud, CancellationToken ct = default)
    {
        try
        {
            var respuesta = await http.PostAsJsonAsync("api/checkin", solicitud, Json, ct);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<CheckInResponse>(Json, ct);
            return cuerpo is not null
                ? Resultado<CheckInResponse>.Exito(cuerpo)
                : Resultado<CheckInResponse>.Falla($"Respuesta inesperada del servidor ({(int)respuesta.StatusCode}).");
        }
        catch (Exception ex)
        {
            return Resultado<CheckInResponse>.Falla(MensajeDeError(ex));
        }
    }

    // GET /api/eventos/5/prediccion  (componente de IA)
    public Task<Resultado<PrediccionDto>> ObtenerPrediccionAsync(int eventoId, CancellationToken ct = default)
        => LeerAsync(async () =>
            await http.GetFromJsonAsync<PrediccionDto>($"api/eventos/{eventoId}/prediccion", Json, ct)
            ?? throw new JsonException("Predicción vacía"));

    private static async Task<Resultado<T>> LeerAsync<T>(Func<Task<T>> accion)
    {
        try
        {
            return Resultado<T>.Exito(await accion());
        }
        catch (Exception ex)
        {
            return Resultado<T>.Falla(MensajeDeError(ex));
        }
    }

    private static string MensajeDeError(Exception ex) => ex switch
    {
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.NotFound } => "No se encontró la información solicitada.",
        TaskCanceledException => "El servidor tardó demasiado. Revisa tu conexión.",
        HttpRequestException => "No se pudo conectar con el servidor. ¿Está corriendo la API?",
        JsonException => "La respuesta del servidor no se pudo interpretar.",
        _ => "Ocurrió un error inesperado."
    };

    private record ProblemaValidacion(Dictionary<string, string[]>? Errors, string? Detail);
}
