namespace Turnos.Domain.Entities;

/// <summary>Un servicio que se puede reservar (por ejemplo, "Corte de pelo", 30 min).</summary>
public class ServiceOffering
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;

    public TimeSpan Duration => TimeSpan.FromMinutes(DurationMinutes);
}
