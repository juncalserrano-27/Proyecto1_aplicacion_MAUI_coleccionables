using CheckInEventos.Api.Modelos;
using CheckInEventos.Shared.Dominio;

namespace CheckInEventos.Api.Datos;

// Datos de ejemplo: alumnos, eventos pasados (historial para la IA) y eventos próximos.
// Se generan con una semilla fija para que siempre salgan iguales.
public static class DatosIniciales
{
    // Ubicación de referencia del campus
    public const double LatCampus = 19.0414;
    public const double LonCampus = -98.2063;

    private static readonly string[] Nombres = ["Ana", "Luis", "María", "Carlos", "Fernanda", "Diego", "Sofía", "Jorge", "Valeria", "Andrés", "Camila", "Miguel", "Daniela", "Ricardo", "Paola"];
    private static readonly string[] Apellidos = ["García", "Hernández", "López", "Martínez", "Pérez", "Sánchez", "Ramírez", "Flores", "Torres", "Díaz"];
    private static readonly string[] Carreras = ["Ing. en Software", "Diseño Gráfico", "Administración", "Medicina", "Psicología", "Derecho"];

    public static void Cargar(CheckInContext db, DateTime ahora)
    {
        if (db.Eventos.Any())
            return;

        var random = new Random(42);

        var asistentes = Enumerable.Range(1, 150).Select(i => new Asistente
        {
            Nombre = $"{Nombres[random.Next(Nombres.Length)]} {Apellidos[random.Next(Apellidos.Length)]}",
            Matricula = $"UM{2022000 + i}",
            Carrera = Carreras[random.Next(Carreras.Length)]
        }).ToList();
        db.Asistentes.AddRange(asistentes);

        // ---- Historial: eventos que ya pasaron (tasa típica de asistencia por tipo) ----
        var historial = new (string Nombre, string Tipo, int DiasAtras, int Inscritos, double Tasa)[]
        {
            ("Conferencia: IA en la industria", "Conferencia", 70, 120, 0.62),
            ("Conferencia: Emprendimiento", "Conferencia", 56, 100, 0.58),
            ("Conferencia: Ciberseguridad", "Conferencia", 42, 130, 0.65),
            ("Conferencia: Salud mental", "Conferencia", 28, 90, 0.55),
            ("Taller de Git y GitHub", "Taller", 63, 40, 0.88),
            ("Taller de Excel avanzado", "Taller", 35, 35, 0.83),
            ("Taller de oratoria", "Taller", 21, 30, 0.80),
            ("Feria de empleo primavera", "Feria de empleo", 77, 200, 0.52),
            ("Feria de prácticas profesionales", "Feria de empleo", 49, 160, 0.56),
            ("Congreso de investigación", "Académico", 60, 80, 0.75),
            ("Seminario de titulación", "Académico", 30, 60, 0.78),
            ("Semana académica de Software", "Académico", 14, 110, 0.72)
        };

        foreach (var h in historial)
        {
            var inicio = ahora.Date.AddDays(-h.DiasAtras).AddHours(11);
            var evento = NuevoEvento(h.Nombre, h.Tipo, inicio, 120, "Auditorio principal", Math.Max(h.Inscritos, 60), h.Inscritos);
            db.Eventos.Add(evento);

            var asistieron = (int)Math.Round(h.Inscritos * h.Tasa);
            foreach (var alumno in asistentes.OrderBy(_ => random.Next()).Take(Math.Min(asistieron, asistentes.Count)))
            {
                evento.Registros.Add(new Registro
                {
                    Asistente = alumno,
                    Timestamp = inicio.AddMinutes(random.Next(-20, 25)),
                    Latitud = LatCampus + (random.NextDouble() - 0.5) * 0.0008,
                    Longitud = LonCampus + (random.NextDouble() - 0.5) * 0.0008,
                    DistanciaMetros = Math.Round(random.NextDouble() * 60, 1)
                });
            }
        }

        // ---- Evento en curso (para probar el tiempo real) ----
        var enCurso = NuevoEvento("Taller de .NET MAUI", "Taller", ahora.AddMinutes(-20), 150, "Laboratorio 3", 35, 30);
        db.Eventos.Add(enCurso);
        foreach (var alumno in asistentes.Take(6))
        {
            enCurso.Registros.Add(new Registro
            {
                Asistente = alumno,
                Timestamp = ahora.AddMinutes(-random.Next(1, 20)),
                Latitud = LatCampus,
                Longitud = LonCampus,
                DistanciaMetros = Math.Round(random.NextDouble() * 40, 1)
            });
        }

        // ---- Próximos eventos (la IA predice su asistencia) ----
        db.Eventos.AddRange(
            NuevoEvento("Feria de empleo otoño", "Feria de empleo", ahora.Date.AddDays(3).AddHours(10), 240, "Explanada central", 150, 320),
            NuevoEvento("Conferencia: Cloud y DevOps", "Conferencia", ahora.Date.AddDays(5).AddHours(12), 120, "Auditorio principal", 100, 120),
            NuevoEvento("Taller de diseño UX", "Taller", ahora.Date.AddDays(7).AddHours(16), 120, "Laboratorio 1", 35, 40));

        db.SaveChanges();
    }

    private static Evento NuevoEvento(string nombre, string tipo, DateTime inicio, int minutos, string lugar, int capacidad, int inscritos) => new()
    {
        Nombre = nombre,
        Tipo = tipo,
        FechaInicio = inicio,
        FechaFin = inicio.AddMinutes(minutos),
        Lugar = lugar,
        Capacidad = capacidad,
        Inscritos = inscritos,
        Latitud = LatCampus,
        Longitud = LonCampus,
        RadioMetros = 150,
        CodigoAcceso = CodigoQr.GenerarCodigo()
    };
}
