using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turnos.Api.Infrastructure;
using Turnos.Application.Dtos;
using Turnos.Application.Services;

namespace Turnos.Api.Controllers;

[ApiController]
[Route("api/appointments")]
[Tags("Turnos")]
[Authorize]
public class AppointmentsController(AppointmentService appointments) : ControllerBase
{
    /// <summary>Reserva un turno para el usuario autenticado.</summary>
    [HttpPost]
    [ProducesResponseType<AppointmentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Book(CreateAppointmentRequest req, CancellationToken ct)
    {
        var created = await appointments.BookAsync(User.ToCurrentUser(), req, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    /// <summary>Turnos del usuario autenticado.</summary>
    [HttpGet("me")]
    public Task<IReadOnlyList<AppointmentResponse>> Mine([FromQuery] bool upcomingOnly, CancellationToken ct) =>
        appointments.GetMineAsync(User.ToCurrentUser(), upcomingOnly, ct);

    [HttpGet("{id:int}")]
    public Task<AppointmentResponse> Get(int id, CancellationToken ct) =>
        appointments.GetAsync(User.ToCurrentUser(), id, ct);

    /// <summary>Agenda completa, filtrable por fecha y profesional (solo administradores).</summary>
    [HttpGet]
    [Authorize(Roles = ClaimsExtensions.AdminRole)]
    public Task<IReadOnlyList<AppointmentResponse>> Search([FromQuery] DateOnly? date, [FromQuery] int? professionalId, CancellationToken ct) =>
        appointments.SearchAsync(date, professionalId, ct);

    /// <summary>Cancela un turno. Los clientes deben hacerlo con al menos 2 horas de anticipación.</summary>
    [HttpPost("{id:int}/cancel")]
    public Task<AppointmentResponse> Cancel(int id, CancellationToken ct) =>
        appointments.CancelAsync(User.ToCurrentUser(), id, ct);
}
