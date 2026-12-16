using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Turnos.Application.Abstractions;
using Turnos.Domain.Entities;

namespace Turnos.Infrastructure.Security;

/// <summary>Genera tokens JWT. Usa la hora real (no el reloj del negocio) porque la validación del token también la usa.</summary>
public class JwtTokenGenerator(IOptions<JwtOptions> options) : ITokenGenerator
{
    public (string Token, DateTime ExpiresAt) Generate(User user)
    {
        var o = options.Value;
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(o.ExpirationMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(o.Issuer, o.Audience, claims,
            notBefore: now, expires: expires, signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
