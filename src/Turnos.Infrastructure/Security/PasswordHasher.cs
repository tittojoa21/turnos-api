using Microsoft.AspNetCore.Identity;
using Turnos.Domain.Entities;
using IPasswordHasher = Turnos.Application.Abstractions.IPasswordHasher;

namespace Turnos.Infrastructure.Security;

/// <summary>Usa el hasher de ASP.NET Core Identity (PBKDF2 con sal y múltiples iteraciones).</summary>
public class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(User user, string password) => _inner.HashPassword(user, password);

    public bool Verify(User user, string password) =>
        _inner.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
