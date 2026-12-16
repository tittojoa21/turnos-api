using Microsoft.EntityFrameworkCore;
using Turnos.Application.Abstractions;
using Turnos.Domain.Entities;

namespace Turnos.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Professional> Professionals => Set<Professional>();
    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();
    public DbSet<ServiceOffering> Services => Set<ServiceOffering>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(u => u.Name).HasMaxLength(80);
            e.Property(u => u.Email).HasMaxLength(160);
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Professional>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(80);
            e.Property(p => p.Specialty).HasMaxLength(80);
            e.HasMany(p => p.WorkingHours).WithOne().HasForeignKey(h => h.ProfessionalId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<WorkingHours>(e => e.Property(h => h.Day).HasConversion<string>().HasMaxLength(10));

        b.Entity<ServiceOffering>(e =>
        {
            e.ToTable("Services");
            e.Property(s => s.Name).HasMaxLength(80);
            e.Property(s => s.Price).HasPrecision(12, 2);
            e.Ignore(s => s.Duration);
        });

        b.Entity<Appointment>(e =>
        {
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(a => a.Professional).WithMany().HasForeignKey(a => a.ProfessionalId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Service).WithMany().HasForeignKey(a => a.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Client).WithMany().HasForeignKey(a => a.ClientId).OnDelete(DeleteBehavior.Restrict);

            // Red de seguridad ante reservas simultáneas: un profesional no puede tener
            // dos turnos confirmados que empiecen a la misma hora.
            e.HasIndex(a => new { a.ProfessionalId, a.Start })
                .IsUnique()
                .HasFilter("\"Status\" = 'Confirmed'");
            e.HasIndex(a => a.ClientId);
        });

        // Los horarios son "hora local del negocio": en PostgreSQL se guardan sin zona horaria.
        if (Database.IsNpgsql())
        {
            foreach (var property in b.Model.GetEntityTypes().SelectMany(t => t.GetProperties())
                         .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?)))
            {
                property.SetColumnType("timestamp without time zone");
            }
        }
    }
}
