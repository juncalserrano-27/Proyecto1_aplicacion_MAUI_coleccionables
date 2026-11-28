using CheckInEventos.Shared.Dominio;
using QRCoder;

namespace CheckInEventos.Movil.Servicios.Dispositivo;

// Genera el QR único de cada evento (QRCoder, sin dependencias nativas)
// y permite compartirlo (imprimirlo, mandarlo por WhatsApp, proyectarlo...).
public class QrGeneradorService
{
    public byte[] GenerarPng(string codigoEvento)
    {
        using var generador = new QRCodeGenerator();
        using var datos = generador.CreateQrCode(CodigoQr.ContenidoQr(codigoEvento), QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(datos).GetGraphic(12);
    }

    // Para mostrarlo en un <img> de Blazor
    public string GenerarDataUri(string codigoEvento)
        => "data:image/png;base64," + Convert.ToBase64String(GenerarPng(codigoEvento));

    // Share de MAUI Essentials: abre la hoja de compartir del sistema
    public async Task CompartirAsync(string codigoEvento, string nombreEvento)
    {
        var ruta = Path.Combine(FileSystem.CacheDirectory, $"qr-{codigoEvento}.png");
        await File.WriteAllBytesAsync(ruta, GenerarPng(codigoEvento));

        await MainThread.InvokeOnMainThreadAsync(() => Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = $"QR de check-in: {nombreEvento}",
            File = new ShareFile(ruta)
        }));
    }
}
