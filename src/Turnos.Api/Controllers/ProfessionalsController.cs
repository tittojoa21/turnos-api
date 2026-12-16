using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turnos.Api.Infrastructure;
using Turnos.Application.Dtos;
using Turnos.Application.Services;

namespace Turnos.Api.Controllers;

[ApiController]
[Route("api/professionals")]
[Tags("Profesionales")]
public class ProfessionalsController(CatalogService catalog) : ControllerBase
{
    /// <summary>Lista los profesionales activos (los administradores pueden incluir inactivos).</summary>
    [HttpGet]
    public Task<IReadOnlyList<ProfessionalResponse>> GetAll([FromQuery] bool includeInactive, CancellationToken ct) =>
        catalog.GetProfessionalsAsync(includeInactive && User.IsInRole(ClaimsExtensions.AdminRole), ct);

    [HttpGet("{id:int}")]
    public Task<ProfessionalResponse> Get(int id, CancellationToken ct) => catalog.GetProfessionalAsync(id, ct);

    /// <summary>Horarios libres de un profesional para un servicio en una fecha.</summary>
    /// <example>GET /api/professionals/1/availability?serviceId=1&amp;date=2027-01-11</example>
    [HttpGet("{id:int}/availability")]
    public Task<AvailabilityResponse> Availability(int id, [FromQuery] int serviceId, [FromQuery] DateOnly date, CancellationToken ct) =>
        catalog.GetAvailabilityAsync(id, serviceId, date, ct);

    [HttpPost]
    [Authorize(Roles = ClaimsExtensions.AdminRole)]
    public async Task<IActionResult> Create(ProfessionalRequest req, CancellationToken ct)
    {
        var created = await catalog.CreateProfessionalAsync(req, ct);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = ClaimsExtensions.AdminRole)]
    public Task<ProfessionalResponse> Update(int id, ProfessionalRequest req, CancellationToken ct) =>
        catalog.UpdateProfessionalAsync(id, req, ct);

    /// <summary>Reemplaza el horario semanal de atención.</summary>
    [HttpPut("{id:int}/schedule")]
    [Authorize(Roles = ClaimsExtensions.AdminRole)]
    public Task<ProfessionalResponse> SetSchedule(int id, IReadOnlyList<WorkingHoursDto> hours, CancellationToken ct) =>
        catalog.SetScheduleAsync(id, hours, ct);

    /// <summary>Da de baja (o reactiva) a un profesional sin borrar su historial de turnos.</summary>
    [HttpPatch("{id:int}/active")]
    [Authorize(Roles = ClaimsExtensions.AdminRole)]
    public async Task<IActionResult> SetActive(int id, [FromQuery] bool value, CancellationToken ct)
    {
        await catalog.SetProfessionalActiveAsync(id, value, ct);
        return NoContent();
    }
}
