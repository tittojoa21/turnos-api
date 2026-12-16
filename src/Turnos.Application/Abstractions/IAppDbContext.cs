using Microsoft.EntityFrameworkCore;
using Turnos.Domain.Entities;

namespace Turnos.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Professional> Professionals { get; }
    DbSet<WorkingHours> WorkingHours { get; }
    DbSet<ServiceOffering> Services { get; }
    DbSet<Appointment> Appointments { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
