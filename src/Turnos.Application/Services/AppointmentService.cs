using Microsoft.EntityFrameworkCore;
using Turnos.Application.Abstractions;
using Turnos.Application.Common;
using Turnos.Application.Dtos;
using Turnos.Domain;
using Turnos.Domain.Entities;
using Turnos.Domain.Services;

namespace Turnos.Application.Services;

public class AppointmentService(IAppDbContext db, TimeProvider clock)
{
    /// <summary>Cuántos días hacia adelante se pueden reservar turnos.</summary>
    public const int BookingWindowDays = 60;

    public async Task<AppointmentResponse> BookAsync(CurrentUser user, CreateAppointmentRequest req, CancellationToken ct = default)
    {
        var now = clock.GetLocalNow().DateTime;
        var start = DateTime.SpecifyKind(req.Start, DateTimeKind.Unspecified);

        if (start <= now)
            throw new DomainException("No se pueden reservar turnos en el pasado.");
        if (start > now.AddDays(BookingWindowDays))
            throw new DomainException($"Solo se puede reservar con hasta {BookingWindowDays} días de anticipación.");

        var professional = await db.Professionals.Include(p => p.WorkingHours)
                               .FirstOrDefaultAsync(p => p.Id == req.ProfessionalId && p.IsActive, ct)
                           ?? throw new NotFoundException($"No existe el profesional {req.ProfessionalId}.");

        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == req.ServiceId && s.IsActive, ct)
                      ?? throw new NotFoundException($"No existe el servicio {req.ServiceId}.");

        var end = start + service.Duration;

        if (!AvailabilityCalculator.FitsInSchedule(professional.WorkingHours, start, end))
            throw new DomainException("El horario elegido está fuera del horario de atención del profesional.");

        var professionalBusy = await db.Appointments.AnyAsync(a =>
            a.ProfessionalId == professional.Id && a.Status == AppointmentStatus.Confirmed &&
            a.Start < end && start < a.End, ct);
        if (professionalBusy)
            throw new ConflictException("Ese horario ya está ocupado.");

        var clientBusy = await db.Appointments.AnyAsync(a =>
            a.ClientId == user.Id && a.Status == AppointmentStatus.Confirmed &&
            a.Start < end && start < a.End, ct);
        if (clientBusy)
            throw new ConflictException("Ya tenés otro turno en ese horario.");

        var appointment = new Appointment
        {
            ProfessionalId = professional.Id,
            ServiceId = service.Id,
            ClientId = user.Id,
            Start = start,
            End = end,
            CreatedAt = now,
        };
        db.Appointments.Add(appointment);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Dos reservas simultáneas del mismo horario: el índice único de la base frena la segunda.
            throw new ConflictException("Ese horario ya está ocupado.");
        }

        return await GetAsync(user, appointment.Id, ct);
    }

    public async Task<AppointmentResponse> GetAsync(CurrentUser user, int id, CancellationToken ct = default)
    {
        var appointment = await WithDetails().FirstOrDefaultAsync(a => a.Id == id, ct)
                          ?? throw new NotFoundException($"No existe el turno {id}.");

        if (!user.IsAdmin && appointment.ClientId != user.Id)
            throw new NotFoundException($"No existe el turno {id}.");

        return appointment.ToResponse();
    }

    public async Task<IReadOnlyList<AppointmentResponse>> GetMineAsync(CurrentUser user, bool upcomingOnly, CancellationToken ct = default)
    {
        var now = clock.GetLocalNow().DateTime;
        var list = await WithDetails()
            .Where(a => a.ClientId == user.Id && (!upcomingOnly || a.Start >= now))
            .OrderBy(a => a.Start)
            .ToListAsync(ct);

        return list.Select(a => a.ToResponse()).ToList();
    }

    /// <summary>Agenda para el administrador, filtrable por día y profesional.</summary>
    public async Task<IReadOnlyList<AppointmentResponse>> SearchAsync(DateOnly? date, int? professionalId, CancellationToken ct = default)
    {
        var query = WithDetails();

        if (date is { } d)
        {
            var from = d.ToDateTime(TimeOnly.MinValue);
            var to = from.AddDays(1);
            query = query.Where(a => a.Start >= from && a.Start < to);
        }

        if (professionalId is { } pid)
            query = query.Where(a => a.ProfessionalId == pid);

        var list = await query.OrderBy(a => a.Start).ToListAsync(ct);
        return list.Select(a => a.ToResponse()).ToList();
    }

    public async Task<AppointmentResponse> CancelAsync(CurrentUser user, int id, CancellationToken ct = default)
    {
        var appointment = await WithDetails().FirstOrDefaultAsync(a => a.Id == id, ct)
                          ?? throw new NotFoundException($"No existe el turno {id}.");

        if (!user.IsAdmin && appointment.ClientId != user.Id)
            throw new NotFoundException($"No existe el turno {id}.");

        appointment.Cancel(clock.GetLocalNow().DateTime, user.IsAdmin);
        await db.SaveChangesAsync(ct);

        return appointment.ToResponse();
    }

    private IQueryable<Appointment> WithDetails() => db.Appointments
        .Include(a => a.Professional)
        .Include(a => a.Service)
        .Include(a => a.Client);
}
