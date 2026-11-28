namespace CheckInEventos.Movil.Servicios.Dispositivo;

public record Ubicacion(double Latitud, double Longitud, double? PrecisionMetros);

// GPS del dispositivo (MAUI Essentials: Geolocation + Permissions).
// Lo usan el check-in (validar que estás en el evento) y el alta de eventos (fijar su ubicación).
public class UbicacionService
{
    public Task<Resultado<Ubicacion>> ObtenerAsync(CancellationToken ct = default)
        // Los permisos y el GPS deben pedirse desde el hilo principal
        => MainThread.InvokeOnMainThreadAsync(() => ObtenerEnHiloPrincipalAsync(ct));

    private static async Task<Resultado<Ubicacion>> ObtenerEnHiloPrincipalAsync(CancellationToken ct)
    {
        try
        {
            var permiso = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (permiso != PermissionStatus.Granted)
                permiso = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (permiso != PermissionStatus.Granted)
                return Resultado<Ubicacion>.Falla("Necesitamos permiso de ubicación para validar que estás en el evento.");

            var solicitud = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(10));
            var ubicacion = await Geolocation.Default.GetLocationAsync(solicitud, ct)
                            ?? await Geolocation.Default.GetLastKnownLocationAsync();

            return ubicacion is null
                ? Resultado<Ubicacion>.Falla("No se pudo obtener tu ubicación. Intenta de nuevo.")
                : Resultado<Ubicacion>.Exito(new Ubicacion(ubicacion.Latitude, ubicacion.Longitude, ubicacion.Accuracy));
        }
        catch (FeatureNotEnabledException)
        {
            return Resultado<Ubicacion>.Falla("Activa la ubicación (GPS) del dispositivo.");
        }
        catch (FeatureNotSupportedException)
        {
            return Resultado<Ubicacion>.Falla("Este dispositivo no tiene GPS.");
        }
        catch (PermissionException)
        {
            return Resultado<Ubicacion>.Falla("Necesitamos permiso de ubicación para validar que estás en el evento.");
        }
        catch (Exception)
        {
            return Resultado<Ubicacion>.Falla("No se pudo obtener tu ubicación.");
        }
    }
}
