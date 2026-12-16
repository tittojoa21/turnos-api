using System.Net;
using System.Net.Http.Json;
using Turnos.Application.Dtos;

namespace Turnos.IntegrationTests;

public class AuthTests(TurnosApiFactory factory) : IClassFixture<TurnosApiFactory>
{
    [Fact]
    public async Task Health_check_responde_ok()
    {
        var res = await factory.CreateClient().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Registro_y_login_devuelven_un_token()
    {
        var client = factory.CreateClient();
        var email = $"nuevo-{Guid.NewGuid():N}@test.com";

        var register = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Juan", email, "Secreta123"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email.ToUpperInvariant(), "Secreta123"));
        var body = await login.Content.ReadFromJsonAsync<AuthResponse>(TestJson.Options);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(body!.Token));
        Assert.Equal("Client", body.User.Role);
    }

    [Fact]
    public async Task No_permite_registrar_dos_veces_el_mismo_email()
    {
        var client = factory.CreateClient();
        var req = new RegisterRequest("Ana", $"dup-{Guid.NewGuid():N}@test.com", "Secreta123");

        await client.PostAsJsonAsync("/api/auth/register", req);
        var second = await client.PostAsJsonAsync("/api/auth/register", req);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Login_con_contrasena_incorrecta_devuelve_401()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest("admin@turnos.dev", "incorrecta"));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Registro_invalido_devuelve_400_con_detalle()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new RegisterRequest("", "no-es-email", "123"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Endpoints_de_admin_estan_protegidos()
    {
        var anonymous = await factory.CreateClient().GetAsync("/api/appointments/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var client = await factory.CreateNewClientAsync();
        var forbidden = await client.PostAsJsonAsync("/api/professionals", new ProfessionalRequest("X", "Y"));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var admin = await factory.CreateAdminClientAsync();
        var created = await admin.PostAsJsonAsync("/api/professionals", new ProfessionalRequest("Sofía Ruiz", "Manicura"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }
}
