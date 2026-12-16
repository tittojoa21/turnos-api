using System.ComponentModel.DataAnnotations;

namespace Turnos.Application.Dtos;

// ---------- Auth ----------
public record RegisterRequest(
    [Required, StringLength(80, MinimumLength = 2)] string Name,
    [Required, EmailAddress] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

public record AuthResponse(string Token, DateTime ExpiresAt, UserResponse User);

public record UserResponse(int Id, string Name, string Email, string Role);

// ---------- Profesionales ----------
public record ProfessionalRequest(
    [Required, StringLength(80, MinimumLength = 2)] string Name,
    [Required, StringLength(80)] string Specialty);

public record WorkingHoursDto(DayOfWeek Day, TimeOnly Start, TimeOnly End);

public record ProfessionalResponse(int Id, string Name, string Specialty, bool IsActive, IReadOnlyList<WorkingHoursDto> WorkingHours);

public record AvailabilityResponse(int ProfessionalId, int ServiceId, DateOnly Date, IReadOnlyList<DateTime> Slots);

// ---------- Servicios ----------
public record ServiceRequest(
    [Required, StringLength(80, MinimumLength = 2)] string Name,
    [Range(5, 480)] int DurationMinutes,
    [Range(0, 10_000_000)] decimal Price);

public record ServiceResponse(int Id, string Name, int DurationMinutes, decimal Price, bool IsActive);

// ---------- Turnos ----------
public record CreateAppointmentRequest(
    [Range(1, int.MaxValue)] int ProfessionalId,
    [Range(1, int.MaxValue)] int ServiceId,
    DateTime Start);

public record AppointmentResponse(
    int Id,
    int ProfessionalId,
    string Professional,
    int ServiceId,
    string Service,
    int ClientId,
    string Client,
    DateTime Start,
    DateTime End,
    decimal Price,
    string Status);
