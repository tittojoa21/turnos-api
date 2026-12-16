using Turnos.Domain;
using Turnos.Domain.Entities;

namespace Turnos.UnitTests;

public class ProfessionalTests
{
    private static Professional NewProfessional() => new() { Name = "Ana", Specialty = "Peluquera" };

    [Fact]
    public void Acepta_franjas_separadas_en_el_mismo_dia()
    {
        var p = NewProfessional();

        p.SetSchedule(
        [
            new WorkingHours { Day = DayOfWeek.Monday, Start = new(9, 0), End = new(13, 0) },
            new WorkingHours { Day = DayOfWeek.Monday, Start = new(14, 0), End = new(18, 0) },
        ]);

        Assert.Equal(2, p.WorkingHours.Count);
    }

    [Fact]
    public void Rechaza_franjas_superpuestas()
    {
        var p = NewProfessional();

        Assert.Throws<DomainException>(() => p.SetSchedule(
        [
            new WorkingHours { Day = DayOfWeek.Monday, Start = new(9, 0), End = new(13, 0) },
            new WorkingHours { Day = DayOfWeek.Monday, Start = new(12, 0), End = new(18, 0) },
        ]));
    }

    [Fact]
    public void Rechaza_una_franja_que_termina_antes_de_empezar()
    {
        Assert.Throws<DomainException>(() => NewProfessional().SetSchedule(
            [new WorkingHours { Day = DayOfWeek.Friday, Start = new(18, 0), End = new(9, 0) }]));
    }
}
