using System.ComponentModel.DataAnnotations;
using CheckInEventos.Shared.Dominio;
using CheckInEventos.Shared.Dtos;

namespace CheckInEventos.Tests;

public class GeoCalculoTests
{
    [Fact]
    public void El_mismo_punto_esta_a_cero_metros()
        => Assert.Equal(0, GeoCalculo.DistanciaMetros(19.0414, -98.2063, 19.0414, -98.2063), 3);

    [Fact]
    public void Calcula_la_distancia_entre_dos_puntos_conocidos()
    {
        // 0.04° de latitud son ~4,448 m
        var distancia = GeoCalculo.DistanciaMetros(19.0414, -98.2063, 19.0814, -98.2063);
        Assert.InRange(distancia, 4440, 4456);
    }

    [Theory]
    [InlineData(140, 150, null, true)]   // dentro del radio
    [InlineData(180, 150, null, false)]  // fuera del radio
    [InlineData(180, 150, 40d, true)]    // fuera, pero dentro del margen de error del GPS
    [InlineData(400, 150, 500d, false)]  // el margen se limita a 100 m
    public void Aplica_el_radio_con_la_precision_del_gps(double distancia, double radio, double? precision, bool esperado)
        => Assert.Equal(esperado, GeoCalculo.DentroDelRadio(distancia, radio, precision));
}

public class CodigoQrTests
{
    [Fact]
    public void Genera_codigos_validos_y_unicos()
    {
        var codigos = Enumerable.Range(0, 1000).Select(_ => CodigoQr.GenerarCodigo()).ToList();

        Assert.All(codigos, c => Assert.Equal(CodigoQr.Longitud, c.Length));
        Assert.All(codigos, c => Assert.Equal(c, CodigoQr.ExtraerCodigo(c)));
        Assert.Equal(codigos.Count, codigos.Distinct().Count());
    }

    [Theory]
    [InlineData("UNIEVENTOS:CHECKIN:F6QSA5PU", "F6QSA5PU")]
    [InlineData("  f6qsa5pu ", "F6QSA5PU")]
    [InlineData("F6QSA5P", null)]          // incompleto
    [InlineData("F6QSA5P0", null)]         // el 0 no está permitido
    [InlineData("https://otra-cosa.com", null)]
    [InlineData("", null)]
    public void Extrae_el_codigo_del_contenido_del_qr(string texto, string? esperado)
        => Assert.Equal(esperado, CodigoQr.ExtraerCodigo(texto));
}

public class NuevoEventoDtoTests
{
    private static NuevoEventoDto Valido() => new()
    {
        Nombre = "Conferencia de IA",
        Tipo = "Conferencia",
        FechaInicio = DateTime.Now.AddDays(2),
        DuracionMinutos = 90,
        Lugar = "Auditorio",
        Capacidad = 100,
        Inscritos = 120,
        Latitud = 19.04,
        Longitud = -98.2,
        RadioMetros = 150
    };

    private static List<ValidationResult> Validar(NuevoEventoDto dto)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void Un_evento_completo_es_valido() => Assert.Empty(Validar(Valido()));

    [Fact]
    public void El_nombre_es_obligatorio()
    {
        var dto = Valido();
        dto.Nombre = "";
        Assert.Contains(Validar(dto), r => r.MemberNames.Contains(nameof(NuevoEventoDto.Nombre)));
    }

    [Fact]
    public void La_capacidad_debe_ser_positiva()
    {
        var dto = Valido();
        dto.Capacidad = 0;
        Assert.Contains(Validar(dto), r => r.MemberNames.Contains(nameof(NuevoEventoDto.Capacidad)));
    }

    [Fact]
    public void Rechaza_un_tipo_que_no_existe()
    {
        var dto = Valido();
        dto.Tipo = "Fiesta";
        Assert.Contains(Validar(dto), r => r.MemberNames.Contains(nameof(NuevoEventoDto.Tipo)));
    }

    [Fact]
    public void Rechaza_fechas_en_el_pasado()
    {
        var dto = Valido();
        dto.FechaInicio = DateTime.Now.AddDays(-3);
        Assert.Contains(Validar(dto), r => r.MemberNames.Contains(nameof(NuevoEventoDto.FechaInicio)));
    }

    [Fact]
    public void Exige_la_ubicacion_del_gps()
    {
        var dto = Valido();
        dto.Latitud = 0;
        dto.Longitud = 0;
        Assert.Contains(Validar(dto), r => r.MemberNames.Contains(nameof(NuevoEventoDto.Latitud)));
    }
}

public class NuevoAsistenteDtoTests
{
    private static List<ValidationResult> Validar(NuevoAsistenteDto dto)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void Un_alumno_completo_es_valido()
        => Assert.Empty(Validar(new NuevoAsistenteDto { Nombre = "Juncal Serrano", Matricula = "UM2023045", Carrera = "Ing. en Software" }));

    [Theory]
    [InlineData("UM123")]       // muy corta
    [InlineData("2023045UM")]   // al revés
    [InlineData("")]            // vacía
    public void Rechaza_matriculas_con_formato_invalido(string matricula)
    {
        var dto = new NuevoAsistenteDto { Nombre = "Juncal Serrano", Matricula = matricula, Carrera = "Derecho" };
        Assert.Contains(Validar(dto), r => r.MemberNames.Contains(nameof(NuevoAsistenteDto.Matricula)));
    }
}
