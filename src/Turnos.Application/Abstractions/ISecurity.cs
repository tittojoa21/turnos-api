using Turnos.Domain.Entities;

namespace Turnos.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}

public interface ITokenGenerator
{
    (string Token, DateTime ExpiresAt) Generate(User user);
}

/// <summary>Datos del usuario autenticado en la petición actual.</summary>
public record CurrentUser(int Id, bool IsAdmin);
