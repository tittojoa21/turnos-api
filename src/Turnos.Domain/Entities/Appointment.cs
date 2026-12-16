namespace Turnos.Domain.Entities;

public enum AppointmentStatus { Confirmed, Cancelled }

public class Appointment
{
    /// <summary>Anticipación mínima para que un cliente cancele su turno.</summary>
    public static readonly TimeSpan CancellationNotice = TimeSpan.FromHours(2);

    public int Id { get; set; }
    public int ProfessionalId { get; set; }
    public Professional? Professional { get; set; }
    public int ServiceId { get; set; }
    public ServiceOffering? Service { get; set; }
    public int ClientId { get; set; }
    public User? Client { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Confirmed;
    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public bool Overlaps(DateTime start, DateTime end) => Start < end && start < End;

    public void Cancel(DateTime now, bool byAdmin)
    {
        if (Status == AppointmentStatus.Cancelled)
            throw new DomainException("El turno ya está cancelado.");

        if (Start <= now)
            throw new DomainException("No se puede cancelar un turno que ya pasó.");

        if (!byAdmin && Start - now < CancellationNotice)
            throw new DomainException(
                $"Los turnos se cancelan con al menos {CancellationNotice.TotalHours:0} horas de anticipación.");

        Status = AppointmentStatus.Cancelled;
        CancelledAt = now;
    }
}
