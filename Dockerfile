# syntax=docker/dockerfile:1
# TRENDVERSE - .NET 10 MVC + Web API container image
# Build:  docker build -t trendverse .
# Run:    docker run -p 8080:8080 trendverse

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TRENDVERSE.sln ./
COPY Trendverse.Web/ Trendverse.Web/
COPY Trendverse.Tests/ Trendverse.Tests/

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

# Run as a non-root user.
RUN adduser --system --uid 1001 appuser && chown -R appuser /app
USER appuser

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD ["dotnet", "Trendverse.Web.dll"]

ENTRYPOINT ["dotnet", "Trendverse.Web.dll"]
