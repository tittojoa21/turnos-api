# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaurar primero para aprovechar la caché de capas de Docker
COPY Turnos.slnx ./
COPY src/Turnos.Domain/Turnos.Domain.csproj src/Turnos.Domain/
COPY src/Turnos.Application/Turnos.Application.csproj src/Turnos.Application/
COPY src/Turnos.Infrastructure/Turnos.Infrastructure.csproj src/Turnos.Infrastructure/
COPY src/Turnos.Api/Turnos.Api.csproj src/Turnos.Api/
RUN dotnet restore src/Turnos.Api/Turnos.Api.csproj

COPY src/ src/
RUN dotnet publish src/Turnos.Api/Turnos.Api.csproj -c Release -o /app --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Turnos.Api.dll"]
