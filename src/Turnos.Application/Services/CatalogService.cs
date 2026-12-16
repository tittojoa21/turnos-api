using Microsoft.EntityFrameworkCore;
using Turnos.Application.Abstractions;
using Turnos.Application.Common;
using Turnos.Application.Dtos;
using Turnos.Domain;
using Turnos.Domain.Entities;
using Turnos.Domain.Services;

namespace Turnos.Application.Services;

/// <summary>Profesionales, sus horarios y los servicios que se ofrecen.</summary>
public class CatalogService(IAppDbContext db, TimeProvider clock)
{
    // ---------- Profesionales ----------

    public async Task<IReadOnlyList<ProfessionalResponse>> GetProfessionalsAsync(bool includeInactive, CancellationToken ct = default)
    {
        var list = await db.Professionals
            .Include(p => p.WorkingHours)
            .Where(p => includeInactive || p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

        return list.Select(p => p.ToResponse()).ToList();
    }

    public async Task<ProfessionalResponse> GetProfessionalAsync(int id, CancellationToken ct = default) =>
        (await FindProfessionalAsync(id, ct)).ToResponse();

    public async Task<ProfessionalResponse> CreateProfessionalAsync(ProfessionalRequest req, CancellationToken ct = default)
    {
        var professional = new Professional { Name = req.Name.Trim(), Specialty = req.Specialty.Trim() };
        db.Professionals.Add(professional);
        await db.SaveChangesAsync(ct);
        return professional.ToResponse();
    }

    public async Task<ProfessionalResponse> UpdateProfessionalAsync(int id, ProfessionalRequest req, CancellationToken ct = default)
    {
        var professional = await FindProfessionalAsync(id, ct);
        professional.Name = req.Name.Trim();
        professional.Specialty = req.Specialty.Trim();
        await db.SaveChangesAsync(ct);
        return professional.ToResponse();
    }

    public async Task SetProfessionalActiveAsync(int id, bool active, CancellationToken ct = default)
    {
        var professional = await FindProfessionalAsync(id, ct);
        professional.IsActive = active;
        await db.SaveChangesAsync(ct);
    }

    public async Task<ProfessionalResponse> SetScheduleAsync(int id, IReadOnlyList<WorkingHoursDto> hours, CancellationToken ct = default)
    {
        var professional = await FindProfessionalAsync(id, ct);

        db.WorkingHours.RemoveRange(professional.WorkingHours);
        professional.SetSchedule(hours.Select(h => new WorkingHours { Day = h.Day, Start = h.Start, End = h.End }));

        await db.SaveChangesAsync(ct);
        return professional.ToResponse();
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(int professionalId, int serviceId, DateOnly date, CancellationToken ct = default)
    {
        var professional = await FindProfessionalAsync(professionalId, ct);
        var service = await FindServiceAsync(serviceId, ct);

        if (!professional.IsActive || !service.IsActive)
            return new AvailabilityResponse(professionalId, serviceId, date, []);

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        var booked = await db.Appointments
            .Where(a => a.ProfessionalId == professionalId
                        && a.Status == AppointmentStatus.Confirmed
                        && a.Start < dayEnd && a.End > dayStart)
            .ToListAsync(ct);

        var slots = AvailabilityCalculator.FreeSlots(
            date, professional.WorkingHours, booked, service.Duration, clock.GetLocalNow().DateTime);

        return new AvailabilityResponse(professionalId, serviceId, date, slots);
    }

    // ---------- Servicios ----------

    public async Task<IReadOnlyList<ServiceResponse>> GetServicesAsync(bool includeInactive, CancellationToken ct = default) =>
        (await db.Services.Where(s => includeInactive || s.IsActive).OrderBy(s => s.Name).ToListAsync(ct))
            .Select(s => s.ToResponse()).ToList();

    public async Task<ServiceResponse> CreateServiceAsync(ServiceRequest req, CancellationToken ct = default)
    {
        var service = new ServiceOffering { Name = req.Name.Trim(), DurationMinutes = req.DurationMinutes, Price = req.Price };
        db.Services.Add(service);
        await db.SaveChangesAsync(ct);
        return service.ToResponse();
    }

    public async Task<ServiceResponse> UpdateServiceAsync(int id, ServiceRequest req, CancellationToken ct = default)
    {
        var service = await FindServiceAsync(id, ct);
        service.Name = req.Name.Trim();
        service.DurationMinutes = req.DurationMinutes;
        service.Price = req.Price;
        await db.SaveChangesAsync(ct);
        return service.ToResponse();
    }

    public async Task SetServiceActiveAsync(int id, bool active, CancellationToken ct = default)
    {
        var service = await FindServiceAsync(id, ct);
        service.IsActive = active;
        await db.SaveChangesAsync(ct);
    }

    // ---------- Helpers ----------

    private async Task<Professional> FindProfessionalAsync(int id, CancellationToken ct) =>
        await db.Professionals.Include(p => p.WorkingHours).FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new NotFoundException($"No existe el profesional {id}.");

    private async Task<ServiceOffering> FindServiceAsync(int id, CancellationToken ct) =>
        await db.Services.FindAsync([id], ct)
        ?? throw new NotFoundException($"No existe el servicio {id}.");
}
