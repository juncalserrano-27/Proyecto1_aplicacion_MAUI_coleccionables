using CheckInEventos.Shared.Dtos;

namespace CheckInEventos.Movil.Servicios;

// Guarda en el teléfono quién es el asistente (almacenamiento local con Preferences),
// así no tiene que escribir su matrícula cada vez que hace check-in.
public class PerfilService
{
    private const string LlaveId = "perfil_id";
    private const string LlaveNombre = "perfil_nombre";
    private const string LlaveMatricula = "perfil_matricula";
    private const string LlaveCarrera = "perfil_carrera";

    public AsistenteDto? Actual
    {
        get
        {
            var matricula = Preferences.Default.Get(LlaveMatricula, string.Empty);
            if (string.IsNullOrEmpty(matricula))
                return null;

            return new AsistenteDto
            {
                Id = Preferences.Default.Get(LlaveId, 0),
                Nombre = Preferences.Default.Get(LlaveNombre, string.Empty),
                Matricula = matricula,
                Carrera = Preferences.Default.Get(LlaveCarrera, string.Empty)
            };
        }
    }

    public void Guardar(AsistenteDto asistente)
    {
        Preferences.Default.Set(LlaveId, asistente.Id);
        Preferences.Default.Set(LlaveNombre, asistente.Nombre);
        Preferences.Default.Set(LlaveMatricula, asistente.Matricula);
        Preferences.Default.Set(LlaveCarrera, asistente.Carrera);
    }

    public void Borrar()
    {
        Preferences.Default.Remove(LlaveId);
        Preferences.Default.Remove(LlaveNombre);
        Preferences.Default.Remove(LlaveMatricula);
        Preferences.Default.Remove(LlaveCarrera);
    }
}
