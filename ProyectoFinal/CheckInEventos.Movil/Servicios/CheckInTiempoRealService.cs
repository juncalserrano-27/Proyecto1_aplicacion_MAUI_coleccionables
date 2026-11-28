using CheckInEventos.Shared.Dtos;
using Microsoft.AspNetCore.SignalR.Client;

namespace CheckInEventos.Movil.Servicios;

// Conexión SignalR con la API: el organizador recibe cada check-in en cuanto ocurre.
// Singleton: una sola conexión para toda la app; las páginas se suscriben al evento NuevoCheckIn.
public sealed class CheckInTiempoRealService : IAsyncDisposable
{
    private readonly HubConnection conexion;
    private int? eventoActual;

    public event Action<RegistroDto>? NuevoCheckIn;
    public event Action<bool>? ConexionCambio;

    public bool Conectado => conexion.State == HubConnectionState.Connected;

    public CheckInTiempoRealService()
    {
        conexion = new HubConnectionBuilder()
            .WithUrl(new Uri(new Uri(MauiProgram.UrlApi), "hubs/checkin"))
            .WithAutomaticReconnect()
            .Build();

        conexion.On<RegistroDto>("NuevoCheckIn", registro => NuevoCheckIn?.Invoke(registro));

        // Si se cae la red y vuelve, se vuelve a unir al grupo del evento
        conexion.Reconnected += async _ =>
        {
            if (eventoActual is int id)
                await conexion.InvokeAsync("UnirseEvento", id);
            ConexionCambio?.Invoke(true);
        };
        conexion.Reconnecting += _ => { ConexionCambio?.Invoke(false); return Task.CompletedTask; };
        conexion.Closed += _ => { ConexionCambio?.Invoke(false); return Task.CompletedTask; };
    }

    public async Task<bool> UnirseAsync(int eventoId)
    {
        try
        {
            if (conexion.State == HubConnectionState.Disconnected)
                await conexion.StartAsync();

            await conexion.InvokeAsync("UnirseEvento", eventoId);
            eventoActual = eventoId;
            ConexionCambio?.Invoke(true);
            return true;
        }
        catch (Exception)
        {
            ConexionCambio?.Invoke(false);
            return false;
        }
    }

    public async Task SalirAsync(int eventoId)
    {
        eventoActual = null;
        try
        {
            if (conexion.State == HubConnectionState.Connected)
                await conexion.InvokeAsync("SalirEvento", eventoId);
        }
        catch (Exception)
        {
            // Si ya no hay conexión no hay nada que limpiar
        }
    }

    public ValueTask DisposeAsync() => conexion.DisposeAsync();
}
