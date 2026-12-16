namespace Turnos.Domain.Entities;

public class Professional
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Specialty { get; set; }
    public bool IsActive { get; set; } = true;
    public List<WorkingHours> WorkingHours { get; set; } = [];

    /// <summary>Reemplaza el horario semanal, validando que no haya franjas superpuestas en un mismo día.</summary>
    public void SetSchedule(IEnumerable<WorkingHours> hours)
    {
        var list = hours.ToList();

        foreach (var h in list)
        {
            if (h.End <= h.Start)
                throw new DomainException($"La franja del {h.Day} termina antes de empezar.");
        }

        var overlapping = list
            .GroupBy(h => h.Day)
            .Any(day => day.OrderBy(h => h.Start)
                .Zip(day.OrderBy(h => h.Start).Skip(1))
                .Any(pair => pair.Second.Start < pair.First.End));

        if (overlapping)
            throw new DomainException("Hay franjas horarias superpuestas en un mismo día.");

        WorkingHours.Clear();
        WorkingHours.AddRange(list);
    }
}

public class WorkingHours
{
    public int Id { get; set; }
    public int ProfessionalId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
}
