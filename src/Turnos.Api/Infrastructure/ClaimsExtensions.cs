using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Turnos.Application.Abstractions;

namespace Turnos.Api.Infrastructure;

public static class ClaimsExtensions
{
    public const string AdminRole = "Admin";

    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var id = principal.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(id, out var userId))
            throw new UnauthorizedAccessException("Token inválido.");

        return new CurrentUser(userId, principal.IsInRole(AdminRole));
    }
}
