using Microsoft.EntityFrameworkCore;
using Turnos.Application.Abstractions;
using Turnos.Application.Common;
using Turnos.Application.Dtos;
using Turnos.Domain.Entities;

namespace Turnos.Application.Services;

public class AuthService(IAppDbContext db, IPasswordHasher hasher, ITokenGenerator tokens, TimeProvider clock)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest req, CancellationToken ct = default)
    {
        var email = req.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("Ya existe una cuenta con ese email.");

        var user = new User
        {
            Name = req.Name.Trim(),
            Email = email,
            Role = UserRole.Client,
            CreatedAt = clock.GetLocalNow().DateTime,
        };
        user.PasswordHash = hasher.Hash(user, req.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return BuildResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        // Mismo mensaje en ambos casos para no revelar qué emails están registrados.
        if (user is null || !hasher.Verify(user, req.Password))
            throw new UnauthorizedAccessException("Email o contraseña incorrectos.");

        return BuildResponse(user);
    }

    private AuthResponse BuildResponse(User user)
    {
        var (token, expiresAt) = tokens.Generate(user);
        return new AuthResponse(token, expiresAt, user.ToResponse());
    }
}
