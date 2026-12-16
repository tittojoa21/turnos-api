using Turnos.Application.Dtos;
using Turnos.Domain.Entities;

namespace Turnos.Application.Services;

internal static class Mapping
{
    public static UserResponse ToResponse(this User u) => new(u.Id, u.Name, u.Email, u.Role.ToString());

    public static ServiceResponse ToResponse(this ServiceOffering s) =>
        new(s.Id, s.Name, s.DurationMinutes, s.Price, s.IsActive);

    public static ProfessionalResponse ToResponse(this Professional p) => new(
        p.Id, p.Name, p.Specialty, p.IsActive,
        p.WorkingHours.OrderBy(h => h.Day).ThenBy(h => h.Start)
            .Select(h => new WorkingHoursDto(h.Day, h.Start, h.End)).ToList());

    public static AppointmentResponse ToResponse(this Appointment a) => new(
        a.Id,
        a.ProfessionalId, a.Professional?.Name ?? "",
        a.ServiceId, a.Service?.Name ?? "",
        a.ClientId, a.Client?.Name ?? "",
        a.Start, a.End,
        a.Service?.Price ?? 0,
        a.Status.ToString());
}
