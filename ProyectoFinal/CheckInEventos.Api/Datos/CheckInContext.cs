using CheckInEventos.Api.Modelos;
using Microsoft.EntityFrameworkCore;

namespace CheckInEventos.Api.Datos;

public class CheckInContext(DbContextOptions<CheckInContext> options) : DbContext(options)
{
    public DbSet<Evento> Eventos => Set<Evento>();
    public DbSet<Asistente> Asistentes => Set<Asistente>();
    public DbSet<Registro> Registros => Set<Registro>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Evento>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
            e.Property(x => x.CodigoAcceso).HasMaxLength(16).IsRequired();
            e.HasIndex(x => x.CodigoAcceso).IsUnique();
            e.HasMany(x => x.Registros).WithOne(r => r.Evento).HasForeignKey(r => r.EventoId);
        });

        modelBuilder.Entity<Asistente>(a =>
        {
            a.Property(x => x.Matricula).HasMaxLength(20).IsRequired();
            a.HasIndex(x => x.Matricula).IsUnique();
            a.HasMany(x => x.Registros).WithOne(r => r.Asistente).HasForeignKey(r => r.AsistenteId);
        });

        // Un asistente solo puede hacer check-in una vez por evento (lo garantiza la BD)
        modelBuilder.Entity<Registro>()
            .HasIndex(r => new { r.EventoId, r.AsistenteId })
            .IsUnique();
    }
}
