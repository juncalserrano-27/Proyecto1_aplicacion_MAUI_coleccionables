using System.Security.Cryptography;

namespace CheckInEventos.Shared.Dominio;

// Formato del QR de cada evento: "UNIEVENTOS:CHECKIN:<código>"
// El código es aleatorio y único; también sirve para teclearlo a mano si la cámara falla.
public static class CodigoQr
{
    private const string Prefijo = "UNIEVENTOS:CHECKIN:";

    // Sin 0/O ni 1/I/L para que no se confundan al teclearlo
    private const string Caracteres = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    public const int Longitud = 8;

    public static string GenerarCodigo()
    {
        Span<char> codigo = stackalloc char[Longitud];
        for (var i = 0; i < Longitud; i++)
            codigo[i] = Caracteres[RandomNumberGenerator.GetInt32(Caracteres.Length)];
        return new string(codigo);
    }

    public static string ContenidoQr(string codigo) => Prefijo + codigo;

    // Acepta el contenido completo del QR o solo el código tecleado
    public static string? ExtraerCodigo(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return null;

        var limpio = texto.Trim().ToUpperInvariant();
        if (limpio.StartsWith(Prefijo))
            limpio = limpio[Prefijo.Length..];

        return limpio.Length == Longitud && limpio.All(Caracteres.Contains) ? limpio : null;
    }
}
