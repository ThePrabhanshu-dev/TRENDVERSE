# syntax=docker/dockerfile:1
# TRENDVERSE - .NET 10 MVC + Web API container image
# Build:  docker build -t trendverse .
# Run:    docker run -p 8080:8080 trendverse

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TRENDVERSE.sln ./
COPY Trendverse.Web/ Trendverse.Web/

RUN dotnet restore Trendverse.Web/Trendverse.Web.csproj
RUN dotnet publish Trendverse.Web/Trendverse.Web.csproj \
      -c Release \
      -o /app/publish \
      /p:UseAppHost=false \
      /p:GenerateDocumentationFile=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

EXPOSE 8080

COPY --from=build /app/publish .

# Run as a non-root user. The Debian-based runtime image ships useradd, not adduser.
RUN useradd --system --uid 1001 --create-home appuser && chown -R appuser /app
USER appuser

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /api/health HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && timeout 3 cat <&3 | grep -q '\"status\":\"ok\"'"]

ENTRYPOINT ["dotnet", "Trendverse.Web.dll"]
