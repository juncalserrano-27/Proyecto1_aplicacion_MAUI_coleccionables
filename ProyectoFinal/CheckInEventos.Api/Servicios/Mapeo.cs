using CheckInEventos.Api.Modelos;
using CheckInEventos.Shared.Dtos;

namespace CheckInEventos.Api.Servicios;

// Convierte entidades de la BD a DTOs: la API nunca expone sus entidades en /api
public static class Mapeo
{
    public static AsistenteDto AAsistenteDto(Asistente a) => new()
    {
        Id = a.Id,
        Nombre = a.Nombre,
        Matricula = a.Matricula,
        Carrera = a.Carrera
    };

    public static RegistroDto ARegistroDto(Registro r, Asistente a) => new()
    {
        Id = r.Id,
        EventoId = r.EventoId,
        AsistenteId = r.AsistenteId,
        Timestamp = r.Timestamp,
        Latitud = r.Latitud,
        Longitud = r.Longitud,
        DistanciaMetros = r.DistanciaMetros,
        Asistente = AAsistenteDto(a)
    };

    public static EventoDto AEventoDto(Evento e) => new()
    {
        Id = e.Id,
        Nombre = e.Nombre,
        Tipo = e.Tipo,
        FechaInicio = e.FechaInicio,
        FechaFin = e.FechaFin,
        Lugar = e.Lugar,
        Capacidad = e.Capacidad,
        Inscritos = e.Inscritos,
        Latitud = e.Latitud,
        Longitud = e.Longitud,
        RadioMetros = e.RadioMetros,
        CodigoAcceso = e.CodigoAcceso
    };
}
