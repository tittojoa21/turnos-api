using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Turnos.Api.Infrastructure;
using Turnos.Application.Dtos;
using Turnos.Application.Services;

namespace Turnos.Api.Controllers;

[ApiController]
[Route("api/services")]
[Tags("Servicios")]
public class ServicesController(CatalogService catalog) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ServiceResponse>> GetAll([FromQuery] bool includeInactive, CancellationToken ct) =>
        catalog.GetServicesAsync(includeInactive && User.IsInRole(ClaimsExtensions.AdminRole), ct);

    [HttpPost]
    [Authorize(Roles = ClaimsExtensions.AdminRole)]
    public async Task<IActionResult> Create(ServiceRequest req, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await catalog.CreateServiceAsync(req, ct));

    [HttpPut("{id:int}")]
    [Authorize(Roles = ClaimsExtensions.AdminRole)]
    public Task<ServiceResponse> Update(int id, ServiceRequest req, CancellationToken ct) =>
        catalog.UpdateServiceAsync(id, req, ct);

    [HttpPatch("{id:int}/active")]
    [Authorize(Roles = ClaimsExtensions.AdminRole)]
    public async Task<IActionResult> SetActive(int id, [FromQuery] bool value, CancellationToken ct)
    {
        await catalog.SetServiceActiveAsync(id, value, ct);
        return NoContent();
    }
}
