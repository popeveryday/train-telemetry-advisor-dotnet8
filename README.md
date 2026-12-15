# Train Telemetry & Advisory API (.NET 8)

A lightweight, production-structured ASP.NET Core 8 Web API inspired by railway **Driver Advisory Systems (DAS)** and real-time train telemetry monitoring. It ingests train speed, track gradient, door/brake status, and signal aspect telemetry, computes driver advisories and safety alerts, persists records to PostgreSQL via Entity Framework Core, and exposes health checks and automated tests.

## Architecture & Tech Stack

- **Framework:** ASP.NET Core Web API (`.NET 8`) with built-in Dependency Injection
- **Error Handling:** Centralized `ExceptionHandlingMiddleware` returning RFC 7807 `ProblemDetails` with `traceId`
- **Persistence:** Entity Framework Core 8 + PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL`) + Code-First Migrations
- **Health Checks:** `/health` endpoint with EF Core `DbContext` connectivity check
- **API Docs:** OpenAPI / Swagger UI (enabled in `Development`)
- **Testing:**
  - `TrainTelemetry.UnitTests`: **xUnit** + **Moq** + EF Core In-Memory (`AdvisoryEvaluator` & `TelemetryService`)
  - `TrainTelemetry.IntegrationTests`: **xUnit** + `WebApplicationFactory<Program>` (end-to-end HTTP pipeline, middleware, and endpoints)
- **DevOps:** Multi-stage `Dockerfile`, `docker-compose.yml` (API + PostgreSQL 16), and GitHub Actions CI (`.github/workflows/ci.yml`)

### Solution Structure

```text
TrainTelemetryAdvisory/
├── .github/workflows/ci.yml
├── src/TrainTelemetry.Api/
│   ├── Controllers/TelemetryController.cs
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   └── Migrations/
│   ├── Domain/
│   │   ├── Entities/ (TelemetryRecord, AdvisoryAlert)
│   │   └── Enums/ (AdvisoryAction, AlertSeverity, BrakeStatus, DoorStatus, SignalAspect)
│   ├── Dtos/
│   ├── Exceptions/DomainValidationException.cs
│   ├── Middleware/ExceptionHandlingMiddleware.cs
│   ├── Services/ (AdvisoryEvaluator, TelemetryService)
│   └── Program.cs
├── tests/
│   ├── TrainTelemetry.UnitTests/
│   └── TrainTelemetry.IntegrationTests/
├── Dockerfile
└── docker-compose.yml
```

## Advisory & Safety Evaluation Rules

`AdvisoryEvaluator` evaluates incoming telemetry deterministically:

1. **Safety Overrides (Critical Alerts):**
   - `DOOR_OPEN_IN_MOTION`: Door is `Open` while `SpeedKmh > 0.5` -> recommends `EmergencyBrake`
   - `RED_SIGNAL_APPROACH`: Signal is `Red` while `SpeedKmh > 0.5` -> recommends `EmergencyBrake`
   - `BRAKE_SYSTEM_DEGRADED`: Brake status is `Degraded` -> recommends `Brake` if moving
   - `OVERSPEED_LIMIT`: `SpeedKmh > SpeedLimitKmh` -> recommends `Brake`
2. **Warnings:**
   - `APPROACHING_SPEED_LIMIT`: Speed is within `5 km/h` of `SpeedLimitKmh`
3. **Driver Advisory (DAS):**
   - Recommends `Accelerate`, `Maintain`, `Coast` (e.g., on downhill gradients `<= -1.0%` or yellow signals above target), or `Brake` based on `TargetSpeedKmh`, `SpeedLimitKmh`, `GradientPercent`, and `SignalAspect`.

## API Endpoints

| Method | Route | Description |
| :--- | :--- | :--- |
| `POST` | `/api/telemetry` | Ingest telemetry, compute advisory & alerts, persist to DB (`201 Created`) |
| `GET` | `/api/telemetry/trains/{trainId}?limit=20` | Retrieve recent telemetry & advisories for a train |
| `GET` | `/api/telemetry/alerts?severity=Critical&limit=50` | Query generated alerts (optional severity filter) |
| `GET` | `/health` | Service & database health check |

### Example Request (`POST /api/telemetry`)

```json
{
  "trainId": "IC3-502",
  "routeSegment": "CPH-RINGSTED-01",
  "speedKmh": 148,
  "targetSpeedKmh": 120,
  "speedLimitKmh": 140,
  "gradientPercent": 0.0,
  "doorStatus": "Closed",
  "brakeStatus": "Normal",
  "signalAspect": "Green"
}
```

## Running with Docker

```bash
docker compose up --build
```

- API & Swagger UI: `http://localhost:8080/swagger`
- Health Check: `http://localhost:8080/health`

To apply EF Core migrations against the running PostgreSQL container:

```bash
dotnet tool restore
dotnet ef database update --project src/TrainTelemetry.Api
```

## Running Locally (Without Docker)

1. Ensure PostgreSQL is running and update `ConnectionStrings:DefaultConnection` in `src/TrainTelemetry.Api/appsettings.json` if needed.
2. Apply migrations and run the API:

```bash
dotnet tool restore
dotnet ef database update --project src/TrainTelemetry.Api
dotnet run --project src/TrainTelemetry.Api
```

## Running Tests

```bash
dotnet test --verbosity normal
```

> **Note:** If you only have the .NET 9 SDK installed locally without the .NET 8 runtime, run:
> `DOTNET_ROLL_FORWARD=Major dotnet test --verbosity normal`

### Latest Test Results

- **Unit Tests (`TrainTelemetry.UnitTests`):** 10 passed, 0 failed, 0 skipped
- **Integration Tests (`TrainTelemetry.IntegrationTests`):** 3 passed, 0 failed, 0 skipped

## Deploying to Render (Free Tier)

This repository includes a `render.yaml` Blueprint that provisions a free PostgreSQL database and deploys the API via `Dockerfile` with automatic EF Core migrations on startup and Swagger UI enabled:

1. Push this repository to GitHub.
2. In the [Render Dashboard](https://dashboard.render.com/), click **New +** -> **Blueprint** and select your repository.
3. Render will create `train-telemetry-db` and `train-telemetry-api`. Once live, open `/swagger` or `/health`.

## CI/CD

Every push or pull request to `main` / `master` triggers `.github/workflows/ci.yml`:

1. **CI (`build-and-test`):** Sets up `.NET 8.0.x`, restores packages, builds in `Release` configuration, and runs all unit and integration tests.
2. **CD (`publish-image`):** On pushes to `main` / `master`, builds the Docker image and pushes it to GitHub Container Registry (`ghcr.io/<owner>/train-telemetry-api:latest`).
