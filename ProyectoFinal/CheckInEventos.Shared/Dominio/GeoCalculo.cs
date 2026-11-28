namespace CheckInEventos.Shared.Dominio;

// Cálculos de geolocalización usados para validar el check-in
public static class GeoCalculo
{
    private const double RadioTierraMetros = 6_371_000;

    // Distancia en metros entre dos coordenadas (fórmula de Haversine)
    public static double DistanciaMetros(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = AGrados(lat2 - lat1);
        var dLon = AGrados(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(AGrados(lat1)) * Math.Cos(AGrados(lat2))
              * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        return RadioTierraMetros * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    // El GPS tiene margen de error: se descuenta la precisión reportada (máx. 100 m)
    // para no rechazar a alguien que sí está en el lugar pero con mala señal.
    public static bool DentroDelRadio(double distanciaMetros, double radioMetros, double? precisionMetros)
    {
        var tolerancia = Math.Min(precisionMetros ?? 0, 100);
        return distanciaMetros - tolerancia <= radioMetros;
    }

    private static double AGrados(double grados) => grados * Math.PI / 180;
}
