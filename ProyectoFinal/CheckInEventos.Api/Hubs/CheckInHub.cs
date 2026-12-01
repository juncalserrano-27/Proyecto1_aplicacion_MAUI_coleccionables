using CheckInEventos.Api.Servicios;
using CheckInEventos.Shared.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace CheckInEventos.Api.Hubs;

// Canal en tiempo real: el organizador se une al grupo del evento
// y recibe cada check-in en cuanto ocurre (sin recargar la pantalla).
public class CheckInHub : Hub
{
    public const string Ruta = "/hubs/checkin";
    public const string EventoNuevoCheckIn = "NuevoCheckIn";

    public static string Grupo(int eventoId) => $"evento-{eventoId}";

    public Task UnirseEvento(int eventoId)
        => Groups.AddToGroupAsync(Context.ConnectionId, Grupo(eventoId));

    public Task SalirEvento(int eventoId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, Grupo(eventoId));
}

public class SignalRCheckInNotificador(IHubContext<CheckInHub> hub) : ICheckInNotificador
{
    public Task NotificarAsync(int eventoId, RegistroDto registro)
        => hub.Clients.Group(CheckInHub.Grupo(eventoId)).SendAsync(CheckInHub.EventoNuevoCheckIn, registro);
}
