using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Turnos.Api.Infrastructure;

/// <summary>Agrega el esquema "Bearer" al documento OpenAPI para poder probar endpoints protegidos desde /docs.</summary>
public class BearerSecurityTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken ct)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Pegá el token que devuelve /api/auth/login",
        };
        document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];
        document.Info.Title = "Turnos API";
        document.Info.Description = "API REST para reservar turnos con profesionales.";
        return Task.CompletedTask;
    }
}
