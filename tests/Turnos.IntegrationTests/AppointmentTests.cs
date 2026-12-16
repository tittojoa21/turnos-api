using System.Net;
using System.Net.Http.Json;
using Turnos.Application.Dtos;

namespace Turnos.IntegrationTests;

/// <summary>
/// Datos sembrados: profesional 1 (Lucía) atiende lunes a viernes 9-13 y 15-19;
/// servicio 1 = "Corte de pelo" (30 min). El reloj marca el lunes 4/1/2027 a las 8:00.
/// Cada test usa su propio horario para no depender del orden de ejecución.
/// </summary>
public class AppointmentTests(TurnosApiFactory factory) : IClassFixture<TurnosApiFactory>
{
    private static readonly DateOnly Tuesday = new(2027, 1, 5);

    private static CreateAppointmentRequest At(DateOnly day, int hour, int minute = 0) =>
        new(1, 1, day.ToDateTime(new TimeOnly(hour, minute)));

    [Fact]
    public async Task Consultar_disponibilidad_devuelve_horarios_dentro_de_la_franja()
    {
        var res = await factory.CreateClient()
            .GetFromJsonAsync<AvailabilityResponse>("/api/professionals/1/availability?serviceId=1&date=2027-01-05", TestJson.Options);

        Assert.Equal(Tuesday.ToDateTime(new TimeOnly(9, 0)), res!.Slots[0]);
        Assert.Equal(Tuesday.ToDateTime(new TimeOnly(18, 30)), res.Slots[^1]);
        Assert.DoesNotContain(Tuesday.ToDateTime(new TimeOnly(13, 0)), res.Slots);
    }

    [Fact]
    public async Task Reservar_un_turno_lo_saca_de_la_disponibilidad()
    {
        var client = await factory.CreateNewClientAsync();

        var res = await client.PostAsJsonAsync("/api/appointments", At(Tuesday, 10));
        var appointment = await res.Content.ReadFromJsonAsync<AppointmentResponse>(TestJson.Options);

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.Equal("Confirmed", appointment!.Status);
        Assert.Equal(Tuesday.ToDateTime(new TimeOnly(10, 30)), appointment.End);

        var availability = await client.GetFromJsonAsync<AvailabilityResponse>(
            "/api/professionals/1/availability?serviceId=1&date=2027-01-05", TestJson.Options);
        Assert.DoesNotContain(Tuesday.ToDateTime(new TimeOnly(10, 0)), availability!.Slots);
        Assert.DoesNotContain(Tuesday.ToDateTime(new TimeOnly(9, 45)), availability.Slots);

        var mine = await client.GetFromJsonAsync<List<AppointmentResponse>>("/api/appointments/me", TestJson.Options);
        Assert.Single(mine!);
    }

    [Fact]
    public async Task No_se_puede_reservar_un_horario_ocupado()
    {
        var first = await factory.CreateNewClientAsync();
        var second = await factory.CreateNewClientAsync();

        (await first.PostAsJsonAsync("/api/appointments", At(Tuesday, 11))).EnsureSuccessStatusCode();
        var res = await second.PostAsJsonAsync("/api/appointments", At(Tuesday, 11, 15));

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
    }

    [Theory]
    [InlineData(2027, 1, 5, 13, 0)]  // hora de almuerzo
    [InlineData(2027, 1, 10, 10, 0)] // domingo
    [InlineData(2027, 1, 4, 7, 0)]   // en el pasado
    [InlineData(2027, 6, 1, 10, 0)]  // más de 60 días adelante
    public async Task Rechaza_turnos_fuera_del_horario_o_de_la_ventana(int y, int mo, int d, int h, int mi)
    {
        var client = await factory.CreateNewClientAsync();

        var res = await client.PostAsJsonAsync("/api/appointments", new CreateAppointmentRequest(1, 1, new DateTime(y, mo, d, h, mi, 0)));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
    }

    [Fact]
    public async Task Un_cliente_cancela_su_turno_y_el_horario_se_libera()
    {
        var client = await factory.CreateNewClientAsync();
        var created = await (await client.PostAsJsonAsync("/api/appointments", At(Tuesday, 16)))
            .Content.ReadFromJsonAsync<AppointmentResponse>(TestJson.Options);

        var res = await client.PostAsync($"/api/appointments/{created!.Id}/cancel", null);
        var cancelled = await res.Content.ReadFromJsonAsync<AppointmentResponse>(TestJson.Options);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Cancelled", cancelled!.Status);

        var other = await factory.CreateNewClientAsync();
        var rebook = await other.PostAsJsonAsync("/api/appointments", At(Tuesday, 16));
        Assert.Equal(HttpStatusCode.Created, rebook.StatusCode);
    }

    [Fact]
    public async Task No_se_puede_cancelar_con_menos_de_dos_horas()
    {
        var client = await factory.CreateNewClientAsync();
        var today = DateOnly.FromDateTime(TurnosApiFactory.Now.DateTime);
        var created = await (await client.PostAsJsonAsync("/api/appointments", At(today, 9, 30)))
            .Content.ReadFromJsonAsync<AppointmentResponse>(TestJson.Options);

        var res = await client.PostAsync($"/api/appointments/{created!.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
    }

    [Fact]
    public async Task Un_cliente_no_ve_los_turnos_de_otro()
    {
        var owner = await factory.CreateNewClientAsync();
        var stranger = await factory.CreateNewClientAsync();
        var created = await (await owner.PostAsJsonAsync("/api/appointments", At(Tuesday, 17)))
            .Content.ReadFromJsonAsync<AppointmentResponse>(TestJson.Options);

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/appointments/{created!.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync($"/api/appointments/{created.Id}/cancel", null)).StatusCode);
    }

    [Fact]
    public async Task El_admin_ve_la_agenda_del_dia()
    {
        var client = await factory.CreateNewClientAsync();
        var wednesday = new DateOnly(2027, 1, 6);
        (await client.PostAsJsonAsync("/api/appointments", At(wednesday, 9))).EnsureSuccessStatusCode();

        var admin = await factory.CreateAdminClientAsync();
        var agenda = await admin.GetFromJsonAsync<List<AppointmentResponse>>(
            "/api/appointments?date=2027-01-06&professionalId=1", TestJson.Options);

        Assert.Contains(agenda!, a => a.Start == wednesday.ToDateTime(new TimeOnly(9, 0)) && a.Service == "Corte de pelo");
    }
}
