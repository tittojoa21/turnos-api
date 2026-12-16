using Turnos.Domain.Entities;

namespace Turnos.Domain.Services;

/// <summary>
/// Calcula los horarios libres de un profesional para un día, a partir de su horario
/// de atención y de los turnos ya tomados. Es lógica pura: no toca la base de datos.
/// </summary>
public static class AvailabilityCalculator
{
    public static readonly TimeSpan DefaultStep = TimeSpan.FromMinutes(15);

    public static IReadOnlyList<DateTime> FreeSlots(
        DateOnly date,
        IEnumerable<WorkingHours> workingHours,
        IEnumerable<Appointment> booked,
        TimeSpan duration,
        DateTime now,
        TimeSpan? step = null)
    {
        if (duration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration));

        var interval = step ?? DefaultStep;
        var taken = booked.Where(a => a.Status == AppointmentStatus.Confirmed).ToList();
        var slots = new List<DateTime>();

        foreach (var block in workingHours.Where(h => h.Day == date.DayOfWeek).OrderBy(h => h.Start))
        {
            var blockEnd = date.ToDateTime(block.End);

            for (var start = date.ToDateTime(block.Start); start + duration <= blockEnd; start += interval)
            {
                var end = start + duration;
                if (start > now && !taken.Any(a => a.Overlaps(start, end)))
                    slots.Add(start);
            }
        }

        return slots;
    }

    /// <summary>Indica si el rango [start, end) cae completo dentro de alguna franja de atención.</summary>
    public static bool FitsInSchedule(IEnumerable<WorkingHours> workingHours, DateTime start, DateTime end) =>
        start.Date == end.Date &&
        workingHours.Any(h =>
            h.Day == start.DayOfWeek &&
            TimeOnly.FromDateTime(start) >= h.Start &&
            TimeOnly.FromDateTime(end) <= h.End);
}
