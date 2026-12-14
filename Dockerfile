FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY TrainTelemetryAdvisory.sln ./
COPY src/TrainTelemetry.Api/TrainTelemetry.Api.csproj src/TrainTelemetry.Api/
COPY tests/TrainTelemetry.UnitTests/TrainTelemetry.UnitTests.csproj tests/TrainTelemetry.UnitTests/
COPY tests/TrainTelemetry.IntegrationTests/TrainTelemetry.IntegrationTests.csproj tests/TrainTelemetry.IntegrationTests/

RUN dotnet restore src/TrainTelemetry.Api/TrainTelemetry.Api.csproj

COPY src/ src/
RUN dotnet publish src/TrainTelemetry.Api/TrainTelemetry.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
USER $APP_UID

ENTRYPOINT ["dotnet", "TrainTelemetry.Api.dll"]
