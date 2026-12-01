using CheckInEventos.Api.Datos;
using CheckInEventos.Api.Modelos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;

namespace CheckInEventos.Api.Controllers;

// Endpoints OData de solo lectura. [EnableQuery] aplica $filter, $expand, $orderby, $select, $top y $count.
// Las escrituras (crear evento, check-in) van por /api con validaciones de negocio (ver Endpoints).

public class EventosController(CheckInContext db) : ODataController
{
    // GET /odata/Eventos?$expand=Registros&$orderby=FechaInicio
    [EnableQuery(MaxExpansionDepth = 3)]
    public IQueryable<Evento> Get() => db.Eventos;

    // GET /odata/Eventos(5)?$expand=Registros($expand=Asistente)
    [EnableQuery(MaxExpansionDepth = 3)]
    public SingleResult<Evento> Get([FromRoute] int key)
        => SingleResult.Create(db.Eventos.Where(e => e.Id == key));
}

public class AsistentesController(CheckInContext db) : ODataController
{
    // GET /odata/Asistentes?$filter=Matricula eq 'UM2022001'
    [EnableQuery]
    public IQueryable<Asistente> Get() => db.Asistentes;

    [EnableQuery]
    public SingleResult<Asistente> Get([FromRoute] int key)
        => SingleResult.Create(db.Asistentes.Where(a => a.Id == key));
}

public class RegistrosController(CheckInContext db) : ODataController
{
    // GET /odata/Registros?$filter=EventoId eq 5&$expand=Asistente
    [EnableQuery(MaxExpansionDepth = 3)]
    public IQueryable<Registro> Get() => db.Registros;
}
