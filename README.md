# Train Telemetry & Advisory API (.NET 8)

A lightweight, production-structured ASP.NET Core 8 Web API inspired by railway **Driver Advisory Systems (DAS)** and real-time train telemetry monitoring. It ingests train speed, track gradient, door/brake status, and signal aspect telemetry, computes driver advisories and safety alerts, persists records to PostgreSQL via Entity Framework Core, and includes automated tests, Docker support, CI/CD, and cloud deployment.

- **Live API (Swagger UI):** https://train-telemetry-api.onrender.com/swagger
- **Live Health Check:** https://train-telemetry-api.onrender.com/health
- **Postman Collection:** [`postman/TrainTelemetryAdvisory.postman_collection.json`](postman/TrainTelemetryAdvisory.postman_collection.json)

## What Was Built

- **ASP.NET Core Web API (.NET 8):** Controller-based REST API with built-in Dependency Injection (`IAdvisoryEvaluator` as `Singleton`, `ITelemetryService` as `Scoped`) and string-serialized enums (`JsonStringEnumConverter`).
- **Centralized Error Handling:** `ExceptionHandlingMiddleware` catches `DomainValidationException` (`400 Bad Request`) and unexpected exceptions (`500 Internal Server Error`), returning RFC 7807 `ProblemDetails` with `traceId`.
- **Domain & Advisory Engine (`AdvisoryEvaluator`):** Deterministic evaluation of railway safety rules (open doors in motion, red signal approach, degraded brakes, overspeeding) and DAS recommendations (`Accelerate`, `Maintain`, `Coast`, `Brake`, `EmergencyBrake`).
- **Persistence & Migrations:** Entity Framework Core 8 + PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL`), Code-First migrations (`InitialCreate`), automatic `Database.Migrate()` on startup for relational providers, and `DATABASE_URL` URI parsing for cloud environments.
- **Health Checks & OpenAPI:** `/health` endpoint with EF Core `DbContext` connectivity check; Swagger UI enabled in `Development` or when `ENABLE_SWAGGER=true` (with `/` redirecting to `/swagger`).
- **Automated Testing:**
  - `TrainTelemetry.UnitTests` (**xUnit** + **Moq** + EF Core In-Memory): tests `AdvisoryEvaluator` rules and `TelemetryService` orchestration/validation.
  - `TrainTelemetry.IntegrationTests` (**xUnit** + `WebApplicationFactory<Program>`): tests the full HTTP pipeline (`/health`, `POST /api/telemetry`, `GET /api/telemetry/trains/{trainId}`, `GET /api/telemetry/alerts`, and `400 ProblemDetails`).
- **DevOps & Deployment:** Multi-stage `Dockerfile`, `docker-compose.yml` (API + PostgreSQL 16), GitHub Actions CI/CD (`.github/workflows/ci.yml`) publishing to GitHub Container Registry (`ghcr.io`), and Render Blueprint (`render.yaml`).

### Solution Structure

```text
TrainTelemetryAdvisory/
├── .github/workflows/ci.yml
├── postman/
│   └── TrainTelemetryAdvisory.postman_collection.json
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
├── docker-compose.yml
└── render.yaml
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

EF Core migrations run automatically on startup. Once running:
- **Swagger UI:** `http://localhost:8080/swagger`
- **Health Check:** `http://localhost:8080/health`

## Running Locally (Without Docker)

1. Ensure PostgreSQL is running and update `ConnectionStrings:DefaultConnection` in `src/TrainTelemetry.Api/appsettings.json` if needed.
2. Run the API (migrations are applied automatically on startup, or manually via `dotnet ef database update`):

```bash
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

## Testing with Postman

Import `postman/TrainTelemetryAdvisory.postman_collection.json` into Postman. It is pre-configured with `baseUrl = https://train-telemetry-api.onrender.com` (and can be switched to `http://localhost:8080` for local Docker testing).

## Deploying to Render (Free Tier)

This repository includes a `render.yaml` Blueprint that provisions a free PostgreSQL database and deploys the API via `Dockerfile`:

1. Push this repository to GitHub.
2. In the [Render Dashboard](https://dashboard.render.com/), click **New +** -> **Blueprint** and select your repository.
3. Render provisions `train-telemetry-db` and `train-telemetry-api` with `ENABLE_SWAGGER=true` and `DATABASE_URL` linked automatically.

## CI/CD

Every push or pull request to `main` / `master` triggers `.github/workflows/ci.yml`:

1. **CI (`build-and-test`):** Sets up `.NET 8.0.x`, restores packages, builds in `Release` configuration, and runs all unit and integration tests.
2. **CD (`publish-image`):** On pushes to `main` / `master`, builds the Docker image and pushes it to GitHub Container Registry (`ghcr.io/<owner>/train-telemetry-api:latest`).
