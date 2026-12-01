using CheckInEventos.Movil.Servicios;
using CheckInEventos.Movil.Servicios.Dispositivo;
using Microsoft.Extensions.Logging;

namespace CheckInEventos.Movil;

public static class MauiProgram
{
    // Dirección de la API (CheckInEventos.Api corre en el puerto 5090).
    // El emulador de Android ve a la computadora como 10.0.2.2.
    public static string UrlApi =>
        DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2:5090/"
            : "http://localhost:5090/";

    public static MauiApp CreateMauiApp()
    {
        // Fechas y números en español de México sin importar el idioma del dispositivo
        var cultura = new System.Globalization.CultureInfo("es-MX");
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = cultura;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = cultura;

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("72-Regular.ttf", "Fiori72");
                fonts.AddFont("72-Bold.ttf", "Fiori72Bold");
                fonts.AddFont("SAP-icons.ttf", "SAPIcons");
            });

        builder.Services.AddMauiBlazorWebView();

        // Cliente tipado del backend
        builder.Services.AddHttpClient<EventosApiClient>(cliente =>
        {
            cliente.BaseAddress = new Uri(UrlApi);
            cliente.Timeout = TimeSpan.FromSeconds(15);
        });

        // Perfil del asistente guardado en el dispositivo
        builder.Services.AddSingleton<PerfilService>();

        // Capacidades del dispositivo: cámara (QR) y GPS
        builder.Services.AddSingleton<QrLectorService>();
        builder.Services.AddSingleton<UbicacionService>();
        builder.Services.AddSingleton<QrGeneradorService>();

        // Tiempo real (SignalR): una sola conexión para toda la app
        builder.Services.AddSingleton<CheckInTiempoRealService>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
