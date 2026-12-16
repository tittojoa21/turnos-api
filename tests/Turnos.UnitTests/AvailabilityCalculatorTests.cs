using Turnos.Domain.Entities;
using Turnos.Domain.Services;

namespace Turnos.UnitTests;

public class AvailabilityCalculatorTests
{
    // Lunes 4 de enero de 2027
    private static readonly DateOnly Monday = new(2027, 1, 4);
    private static readonly DateTime EarlyMorning = Monday.ToDateTime(new TimeOnly(7, 0));

    private static readonly WorkingHours[] MorningShift =
    [
        new() { Day = DayOfWeek.Monday, Start = new(9, 0), End = new(11, 0) },
    ];

    private static DateTime At(int hour, int minute = 0) => Monday.ToDateTime(new TimeOnly(hour, minute));

    [Fact]
    public void Devuelve_todos_los_horarios_de_la_franja_si_no_hay_turnos()
    {
        var slots = AvailabilityCalculator.FreeSlots(Monday, MorningShift, [], TimeSpan.FromMinutes(30), EarlyMorning, TimeSpan.FromMinutes(30));

        Assert.Equal([At(9), At(9, 30), At(10), At(10, 30)], slots);
    }

    [Fact]
    public void No_ofrece_un_horario_que_terminaria_despues_del_cierre()
    {
        var slots = AvailabilityCalculator.FreeSlots(Monday, MorningShift, [], TimeSpan.FromMinutes(90), EarlyMorning, TimeSpan.FromMinutes(30));

        Assert.Equal([At(9), At(9, 30)], slots);
    }

    [Fact]
    public void Excluye_los_horarios_que_se_superponen_con_un_turno_confirmado()
    {
        var booked = new Appointment { Start = At(9, 30), End = At(10) };

        var slots = AvailabilityCalculator.FreeSlots(Monday, MorningShift, [booked], TimeSpan.FromMinutes(45), EarlyMorning, TimeSpan.FromMinutes(15));

        // 9:00 terminaría 9:45 (choca), 9:15 también; desde 10:00 está libre.
        Assert.DoesNotContain(At(9), slots);
        Assert.DoesNotContain(At(9, 15), slots);
        Assert.Equal(At(10), slots[0]);
    }

    [Fact]
    public void Ignora_los_turnos_cancelados()
    {
        var cancelled = new Appointment { Start = At(9), End = At(9, 30), Status = AppointmentStatus.Cancelled };

        var slots = AvailabilityCalculator.FreeSlots(Monday, MorningShift, [cancelled], TimeSpan.FromMinutes(30), EarlyMorning, TimeSpan.FromMinutes(30));

        Assert.Contains(At(9), slots);
    }

    [Fact]
    public void No_ofrece_horarios_que_ya_pasaron()
    {
        var slots = AvailabilityCalculator.FreeSlots(Monday, MorningShift, [], TimeSpan.FromMinutes(30), At(9, 45), TimeSpan.FromMinutes(30));

        Assert.Equal([At(10), At(10, 30)], slots);
    }

    [Fact]
    public void Devuelve_vacio_si_el_profesional_no_atiende_ese_dia()
    {
        var sunday = new DateOnly(2027, 1, 3);

        var slots = AvailabilityCalculator.FreeSlots(sunday, MorningShift, [], TimeSpan.FromMinutes(30), EarlyMorning.AddDays(-1));

        Assert.Empty(slots);
    }

    [Theory]
    [InlineData(9, 0, 9, 30, true)]
    [InlineData(10, 30, 11, 0, true)]
    [InlineData(10, 45, 11, 15, false)]
    [InlineData(8, 30, 9, 0, false)]
    public void FitsInSchedule_respeta_los_limites_de_la_franja(int h1, int m1, int h2, int m2, bool expected)
    {
        Assert.Equal(expected, AvailabilityCalculator.FitsInSchedule(MorningShift, At(h1, m1), At(h2, m2)));
    }
}
