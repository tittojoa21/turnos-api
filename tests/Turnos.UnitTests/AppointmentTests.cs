using Turnos.Domain;
using Turnos.Domain.Entities;

namespace Turnos.UnitTests;

public class AppointmentTests
{
    private static readonly DateTime Start = new(2027, 1, 4, 15, 0, 0);

    private static Appointment NewAppointment() => new() { Start = Start, End = Start.AddMinutes(30) };

    [Fact]
    public void Un_cliente_puede_cancelar_con_anticipacion_suficiente()
    {
        var appointment = NewAppointment();
        var now = Start.AddHours(-3);

        appointment.Cancel(now, byAdmin: false);

        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
        Assert.Equal(now, appointment.CancelledAt);
    }

    [Fact]
    public void Un_cliente_no_puede_cancelar_con_menos_de_dos_horas()
    {
        var appointment = NewAppointment();

        var ex = Assert.Throws<DomainException>(() => appointment.Cancel(Start.AddMinutes(-90), byAdmin: false));
        Assert.Contains("2 horas", ex.Message);
    }

    [Fact]
    public void Un_administrador_puede_cancelar_sobre_la_hora()
    {
        var appointment = NewAppointment();

        appointment.Cancel(Start.AddMinutes(-10), byAdmin: true);

        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
    }

    [Fact]
    public void No_se_puede_cancelar_dos_veces()
    {
        var appointment = NewAppointment();
        appointment.Cancel(Start.AddDays(-1), byAdmin: false);

        Assert.Throws<DomainException>(() => appointment.Cancel(Start.AddDays(-1), byAdmin: false));
    }

    [Fact]
    public void No_se_puede_cancelar_un_turno_pasado()
    {
        Assert.Throws<DomainException>(() => NewAppointment().Cancel(Start.AddHours(1), byAdmin: true));
    }

    [Theory]
    [InlineData(14, 30, 15, 0, false)] // termina justo cuando empieza
    [InlineData(15, 30, 16, 0, false)] // empieza justo cuando termina
    [InlineData(14, 45, 15, 15, true)]
    [InlineData(15, 10, 15, 20, true)]
    public void Overlaps_considera_rangos_semiabiertos(int h1, int m1, int h2, int m2, bool expected)
    {
        var day = Start.Date;
        Assert.Equal(expected, NewAppointment().Overlaps(day.AddHours(h1).AddMinutes(m1), day.AddHours(h2).AddMinutes(m2)));
    }
}
