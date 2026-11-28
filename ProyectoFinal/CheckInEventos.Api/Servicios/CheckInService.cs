using CheckInEventos.Api.Datos;
using CheckInEventos.Api.Modelos;
using CheckInEventos.Shared.Dominio;
using CheckInEventos.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CheckInEventos.Api.Servicios;

// Avisa a quien esté viendo el evento que llegó alguien (lo implementa SignalR)
public interface ICheckInNotificador
{
    Task NotificarAsync(int eventoId, RegistroDto registro);
}

// Reglas del check-in. Todo se valida en el servidor:
// la app no puede "saltarse" el QR, el horario ni la ubicación.
public class CheckInService(CheckInContext db, ICheckInNotificador notificador, ILogger<CheckInService> logger)
{
    public const int MinutosAntesDeAbrir = 30;

    public async Task<CheckInResponse> RegistrarAsync(CheckInRequest solicitud, DateTime ahora, CancellationToken ct = default)
    {
        var codigo = CodigoQr.ExtraerCodigo(solicitud.Codigo);
        if (codigo is null)
            return Fallo("El código QR no es válido.");

        var evento = await db.Eventos.FirstOrDefaultAsync(e => e.CodigoAcceso == codigo, ct);
        if (evento is null)
            return Fallo("El QR no corresponde a ningún evento.");

        if (ahora < evento.FechaInicio.AddMinutes(-MinutosAntesDeAbrir))
            return Fallo($"El check-in abre {MinutosAntesDeAbrir} minutos antes del evento ({evento.FechaInicio:dd/MM HH:mm}).", evento);

        if (ahora > evento.FechaFin)
            return Fallo("Este evento ya terminó.", evento);

        var matricula = solicitud.Matricula.Trim().ToUpperInvariant();
        var asistente = await db.Asistentes.FirstOrDefaultAsync(a => a.Matricula == matricula, ct);
        if (asistente is null)
            return Fallo("Tu matrícula no está registrada.", evento);

        var previo = await db.Registros.FirstOrDefaultAsync(r => r.EventoId == evento.Id && r.AsistenteId == asistente.Id, ct);
        if (previo is not null)
            return Fallo($"Ya habías registrado tu llegada a las {previo.Timestamp:HH:mm}.", evento);

        var ocupados = await db.Registros.CountAsync(r => r.EventoId == evento.Id, ct);
        if (ocupados >= evento.Capacidad)
            return Fallo("El evento ya llegó a su capacidad máxima.", evento);

        var distancia = GeoCalculo.DistanciaMetros(solicitud.Latitud, solicitud.Longitud, evento.Latitud, evento.Longitud);
        if (!GeoCalculo.DentroDelRadio(distancia, evento.RadioMetros, solicitud.PrecisionMetros))
            return Fallo($"Estás a {distancia:N0} m del evento. Debes estar a menos de {evento.RadioMetros} m.", evento, distancia);

        var registro = new Registro
        {
            EventoId = evento.Id,
            AsistenteId = asistente.Id,
            Timestamp = ahora,
            Latitud = solicitud.Latitud,
            Longitud = solicitud.Longitud,
            DistanciaMetros = Math.Round(distancia, 1)
        };
        db.Registros.Add(registro);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Dos check-ins casi al mismo tiempo: el índice único de la BD rechaza el segundo
            return Fallo("Ya habías registrado tu llegada a este evento.", evento);
        }

        logger.LogInformation("Check-in {Matricula} en evento {EventoId} a {Distancia:N0} m", matricula, evento.Id, distancia);

        await notificador.NotificarAsync(evento.Id, Mapeo.ARegistroDto(registro, asistente));

        return new CheckInResponse
        {
            Exito = true,
            Mensaje = $"¡Bienvenido, {asistente.Nombre}! Tu llegada quedó registrada.",
            EventoId = evento.Id,
            EventoNombre = evento.Nombre,
            DistanciaMetros = registro.DistanciaMetros,
            Timestamp = registro.Timestamp
        };
    }

    private static CheckInResponse Fallo(string mensaje, Evento? evento = null, double? distancia = null) => new()
    {
        Exito = false,
        Mensaje = mensaje,
        EventoId = evento?.Id,
        EventoNombre = evento?.Nombre,
        DistanciaMetros = distancia is null ? null : Math.Round(distancia.Value, 1)
    };
}
