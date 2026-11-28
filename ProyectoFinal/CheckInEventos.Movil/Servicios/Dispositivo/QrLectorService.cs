using SkiaSharp;
using ZXing;
using ZXing.Common;

namespace CheckInEventos.Movil.Servicios.Dispositivo;

// Lee el QR del evento: toma una foto con la cámara (o elige una imagen) y la decodifica con ZXing.
// Funciona igual en Android, iOS y Windows porque la decodificación es 100 % .NET (SkiaSharp + ZXing).
// Resultado con Valor = null y sin Error significa que el usuario canceló.
public class QrLectorService
{
    private const int LadoMaximo = 1600;

    public bool CamaraDisponible => MediaPicker.Default.IsCaptureSupported;

    public Task<Resultado<string?>> EscanearConCamaraAsync()
        => MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (!MediaPicker.Default.IsCaptureSupported)
                return Resultado<string?>.Falla("Este dispositivo no tiene cámara disponible. Elige una imagen del QR.");

            if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
                return Resultado<string?>.Falla("Necesitamos permiso de cámara para escanear el QR.");

            return await LeerAsync(() => MediaPicker.Default.CapturePhotoAsync());
        });

    public Task<Resultado<string?>> LeerDesdeImagenAsync()
        => MainThread.InvokeOnMainThreadAsync(() => LeerAsync(() => MediaPicker.Default.PickPhotoAsync()));

    private static async Task<Resultado<string?>> LeerAsync(Func<Task<FileResult?>> obtenerFoto)
    {
        try
        {
            var foto = await obtenerFoto();
            if (foto is null)
                return Resultado<string?>.Exito(null);

            await using var stream = await foto.OpenReadAsync();
            var texto = await Task.Run(() => Decodificar(stream));

            return texto is null
                ? Resultado<string?>.Falla("No se encontró un QR en la imagen. Acércate y vuelve a intentar.")
                : Resultado<string?>.Exito(texto);
        }
        catch (PermissionException)
        {
            return Resultado<string?>.Falla("La app no tiene permiso para usar la cámara o las fotos.");
        }
        catch (Exception)
        {
            return Resultado<string?>.Falla("No se pudo leer la imagen.");
        }
    }

    // Decodifica un QR desde una imagen (se reduce si es muy grande para que sea rápido)
    public static string? Decodificar(Stream imagen)
    {
        using var original = SKBitmap.Decode(imagen);
        if (original is null)
            return null;

        var bitmap = original;
        var escala = Math.Min(1.0, (double)LadoMaximo / Math.Max(original.Width, original.Height));
        if (escala < 1)
        {
            var info = new SKImageInfo((int)(original.Width * escala), (int)(original.Height * escala));
            bitmap = original.Resize(info, new SKSamplingOptions(SKFilterMode.Linear)) ?? original;
        }

        try
        {
            var lector = new ZXing.SkiaSharp.BarcodeReader
            {
                AutoRotate = true,
                Options = new DecodingOptions
                {
                    TryHarder = true,
                    PossibleFormats = [BarcodeFormat.QR_CODE]
                }
            };
            return lector.Decode(bitmap)?.Text;
        }
        finally
        {
            if (!ReferenceEquals(bitmap, original))
                bitmap.Dispose();
        }
    }
}
