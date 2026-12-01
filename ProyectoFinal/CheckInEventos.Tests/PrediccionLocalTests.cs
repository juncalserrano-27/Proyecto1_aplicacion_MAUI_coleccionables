using CheckInEventos.Api.Servicios.Prediccion;

namespace CheckInEventos.Tests;

public class PrediccionLocalTests
{
    private readonly PrediccionLocal modelo = new();

    [Fact]
    public void Sin_historial_usa_la_tasa_por_defecto()
    {
        var resultado = modelo.Predecir(new EventoAPredecir(1, "Taller", DayOfWeek.Monday, 100, 200), []);

        Assert.Equal(PrediccionLocal.TasaPorDefecto, resultado.TasaAsistencia);
        Assert.Equal(75, resultado.AsistenciaEsperada);
        Assert.Equal("Bajo", resultado.Riesgo);
    }

    [Fact]
    public void Usa_solo_eventos_del_mismo_tipo()
    {
        var historial = new List<HistorialEvento>
        {
            new("Feria de empleo", DayOfWeek.Monday, 100, 50),
            new("Taller", DayOfWeek.Monday, 100, 90)
        };

        var resultado = modelo.Predecir(new EventoAPredecir(1, "Feria de empleo", DayOfWeek.Tuesday, 200, 150), historial);

        Assert.Equal(0.5, resultado.TasaAsistencia);
        Assert.Equal(100, resultado.AsistenciaEsperada);
        Assert.Equal(1, resultado.EventosAnalizados);
    }

    [Fact]
    public void Los_eventos_del_mismo_dia_pesan_doble()
    {
        var historial = new List<HistorialEvento>
        {
            new("Conferencia", DayOfWeek.Friday, 100, 40),   // viernes: peso 2
            new("Conferencia", DayOfWeek.Tuesday, 100, 70)   // martes: peso 1
        };

        var resultado = modelo.Predecir(new EventoAPredecir(1, "Conferencia", DayOfWeek.Friday, 100, 100), historial);

        // (2*40 + 1*70) / (2*100 + 1*100) = 0.5
        Assert.Equal(0.5, resultado.TasaAsistencia);
    }

    [Fact]
    public void Avisa_cuando_se_supera_la_capacidad()
    {
        var historial = new List<HistorialEvento> { new("Feria de empleo", DayOfWeek.Monday, 200, 110) };

        var resultado = modelo.Predecir(new EventoAPredecir(1, "Feria de empleo", DayOfWeek.Monday, 320, 150), historial);

        Assert.True(resultado.SuperaCapacidad);
        Assert.Equal("Alto", resultado.Riesgo);
    }

    [Theory]
    [InlineData(80, 100, "Bajo")]
    [InlineData(95, 100, "Medio")]
    [InlineData(101, 100, "Alto")]
    public void Clasifica_el_riesgo(int esperada, int capacidad, string riesgo)
        => Assert.Equal(riesgo, PrediccionLocal.CalcularRiesgo(esperada, capacidad));
}
