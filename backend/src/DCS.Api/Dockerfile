# ── Stage 1: Build ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and restore as distinct layers for cache efficiency
COPY DCS.sln .
COPY src/DCS.Domain/DCS.Domain.csproj             src/DCS.Domain/
COPY src/DCS.Application/DCS.Application.csproj   src/DCS.Application/
COPY src/DCS.Infrastructure/DCS.Infrastructure.csproj src/DCS.Infrastructure/
COPY src/DCS.Api/DCS.Api.csproj                   src/DCS.Api/
RUN dotnet restore src/DCS.Api/DCS.Api.csproj

# Copy source and publish
COPY src/ src/
RUN dotnet publish src/DCS.Api/DCS.Api.csproj -c Release -o /app/publish --no-restore

# ── Stage 2: Runtime ──────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root user for security
RUN addgroup --system --gid 1001 appgroup \
 && adduser  --system --uid 1001 --ingroup appgroup appuser
USER appuser

COPY --from=build --chown=appuser:appgroup /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "DCS.Api.dll"]
