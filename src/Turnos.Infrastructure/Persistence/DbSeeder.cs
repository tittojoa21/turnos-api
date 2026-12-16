using Microsoft.EntityFrameworkCore;
using Turnos.Application.Abstractions;
using Turnos.Domain.Entities;

namespace Turnos.Infrastructure.Persistence;

/// <summary>Carga un administrador y datos de ejemplo si la base está vacía.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, TimeProvider clock, string adminEmail, string adminPassword)
    {
        if (await db.Users.AnyAsync()) return;

        var now = clock.GetLocalNow().DateTime;
        var admin = new User { Name = "Administrador", Email = adminEmail, Role = UserRole.Admin, CreatedAt = now };
        admin.PasswordHash = hasher.Hash(admin, adminPassword);
        db.Users.Add(admin);

        db.Services.AddRange(
            new ServiceOffering { Name = "Corte de pelo", DurationMinutes = 30, Price = 12000 },
            new ServiceOffering { Name = "Corte y barba", DurationMinutes = 45, Price = 16000 },
            new ServiceOffering { Name = "Coloración", DurationMinutes = 90, Price = 35000 });

        var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

        var lucia = new Professional { Name = "Lucía Fernández", Specialty = "Colorista" };
        lucia.SetSchedule(weekdays.SelectMany(d => new[]
        {
            new WorkingHours { Day = d, Start = new(9, 0), End = new(13, 0) },
            new WorkingHours { Day = d, Start = new(15, 0), End = new(19, 0) },
        }));

        var martin = new Professional { Name = "Martín Gómez", Specialty = "Barbero" };
        martin.SetSchedule(weekdays.Append(DayOfWeek.Saturday)
            .Select(d => new WorkingHours { Day = d, Start = new(10, 0), End = new(18, 0) }));

        db.Professionals.AddRange(lucia, martin);
        await db.SaveChangesAsync();
    }
}
