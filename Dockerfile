# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props global.json ./
COPY src/PruebaTecnica.Domain/PruebaTecnica.Domain.csproj src/PruebaTecnica.Domain/
COPY src/PruebaTecnica.Application/PruebaTecnica.Application.csproj src/PruebaTecnica.Application/
COPY src/PruebaTecnica.Infrastructure/PruebaTecnica.Infrastructure.csproj src/PruebaTecnica.Infrastructure/
COPY src/PruebaTecnica.Api/PruebaTecnica.Api.csproj src/PruebaTecnica.Api/

RUN dotnet restore src/PruebaTecnica.Api/PruebaTecnica.Api.csproj

COPY src/ src/

RUN dotnet publish src/PruebaTecnica.Api/PruebaTecnica.Api.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "PruebaTecnica.Api.dll"]
