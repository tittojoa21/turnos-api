# Turnos API

[![CI](https://github.com/tittojoa21/turnos-api/actions/workflows/ci.yml/badge.svg)](https://github.com/tittojoa21/turnos-api/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-336791)

API REST para **reservar turnos con profesionales** (peluquerías, consultorios, estudios): los clientes ven los horarios libres y reservan; el administrador gestiona profesionales, servicios, horarios y la agenda.

Hecha con **C# / .NET 10**, **Entity Framework Core**, **PostgreSQL**, autenticación **JWT**, tests automatizados y **Docker**.

![Documentación interactiva de la API](docs/documentacion.jpg)

## Qué resuelve

- **Disponibilidad real**: calcula los horarios libres de un profesional según su horario semanal (con cortes, por ejemplo 9-13 y 15-19), la duración del servicio y los turnos ya tomados.
- **Sin turnos superpuestos**: valida en la aplicación y además con un índice único parcial en la base, así dos reservas simultáneas del mismo horario no pueden pasar.
- **Reglas de negocio**: no se reserva en el pasado ni a más de 60 días; el cliente cancela con al menos 2 h de anticipación (el admin, siempre); un cliente no puede tener dos turnos a la vez.
- **Roles**: `Client` y `Admin`, con endpoints protegidos por rol.
- **Errores consistentes** con [ProblemDetails (RFC 9457)](https://www.rfc-editor.org/rfc/rfc9457): 400 validación, 401/403 permisos, 404, 409 conflicto, 422 regla de negocio.

## Arquitectura

```
src/
  Turnos.Domain          Entidades y reglas de negocio puras (sin dependencias)
  Turnos.Application     Casos de uso (servicios), DTOs y contratos
  Turnos.Infrastructure  EF Core, migraciones, JWT, hash de contraseñas, datos de ejemplo
  Turnos.Api             Controllers, autenticación, manejo de errores, OpenAPI
tests/
  Turnos.UnitTests         Reglas de dominio (disponibilidad, cancelación, horarios)
  Turnos.IntegrationTests  La API completa en memoria con WebApplicationFactory
```

Las dependencias van hacia adentro: `Api → Infrastructure → Application → Domain`. El dominio no conoce la base de datos ni HTTP, por eso la lógica de disponibilidad se testea sin levantar nada.

El "ahora" se inyecta con `TimeProvider`, así los tests usan un reloj fijo y son reproducibles.

## Cómo correrlo

### Opción 1: Docker (API + PostgreSQL)

```bash
docker compose up --build
```

Abrí http://localhost:8080/docs para ver y probar la API.

### Opción 2: .NET local (con SQLite, sin instalar nada más)

```bash
dotnet run --project src/Turnos.Api
```

Abre http://localhost:5080/docs. La base `turnos.db` se crea sola con datos de ejemplo.

### Usuario de ejemplo

| Email | Contraseña | Rol |
|---|---|---|
| `admin@turnos.dev` | `Admin1234!` | Admin |

También podés registrar clientes con `POST /api/auth/register`.

## Endpoints principales

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| POST | `/api/auth/register` | Público | Crear cuenta de cliente |
| POST | `/api/auth/login` | Público | Obtener token JWT |
| GET | `/api/professionals` | Público | Profesionales y sus horarios |
| GET | `/api/professionals/{id}/availability?serviceId=&date=` | Público | Horarios libres |
| GET | `/api/services` | Público | Servicios con duración y precio |
| POST | `/api/appointments` | Cliente | Reservar turno |
| GET | `/api/appointments/me` | Cliente | Mis turnos |
| POST | `/api/appointments/{id}/cancel` | Cliente / Admin | Cancelar turno |
| GET | `/api/appointments?date=&professionalId=` | Admin | Agenda del día |
| POST/PUT | `/api/professionals`, `/api/services` | Admin | Alta y edición |
| PUT | `/api/professionals/{id}/schedule` | Admin | Horario semanal |
| GET | `/health` | Público | Estado de la API y la base |

Hay ejemplos listos para usar en [`src/Turnos.Api/Turnos.Api.http`](src/Turnos.Api/Turnos.Api.http).

### Ejemplo: reservar un turno

```http
POST /api/appointments
Authorization: Bearer <token>
Content-Type: application/json

{ "professionalId": 1, "serviceId": 1, "start": "2027-01-11T10:00:00" }
```

```json
{
  "id": 1,
  "professional": "Lucía Fernández",
  "service": "Corte de pelo",
  "start": "2027-01-11T10:00:00",
  "end": "2027-01-11T10:30:00",
  "price": 12000,
  "status": "Confirmed"
}
```

Si el horario ya está tomado:

```json
{ "status": 409, "title": "Conflicto", "detail": "Ese horario ya está ocupado." }
```

## Tests

```bash
dotnet test
```

39 tests: unitarios sobre las reglas de dominio y de integración que levantan la API completa (autenticación, permisos, reservas, superposición, cancelaciones). GitHub Actions los corre en cada push y además levanta la imagen Docker contra PostgreSQL real para verificar migraciones y datos de ejemplo.

## Tecnologías

C# 14 · .NET 10 · ASP.NET Core Web API · Entity Framework Core 10 · PostgreSQL / SQLite · JWT Bearer · ASP.NET Core Identity PasswordHasher · OpenAPI + Scalar · xUnit · WebApplicationFactory · Docker · GitHub Actions

## Próximos pasos

- Notificaciones por email al reservar y cancelar
- Recordatorios automáticos (background service)
- Frontend en Angular para clientes y administrador

---

Joaquín Rodríguez Gala · [LinkedIn](https://www.linkedin.com/in/joaqu%C3%ADn-rodr%C3%ADguez-gala-2022a0279/)
