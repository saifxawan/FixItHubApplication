# FixItHub — Maintenance Service System

**Course:** CS 301 L — Full-Stack Web Development Lab (Fall 2026, Air University Islamabad)  
**Target Platform:** .NET 10.0 (`net10.0` backend, `net10.0-windows10.0.19041.0` primary MAUI Blazor Hybrid desktop client, `net10.0-android` supported)

## 1. Project Overview

FixItHub is a multi-tier maintenance management system built with **ASP.NET Core Web API**, **ASP.NET Core Identity + JWT + Refresh Token Rotation**, **Entity Framework Core**, **SQLite** (client offline cache & sync queue, plus local dev DB), and **.NET MAUI Blazor Hybrid**.

## 2. Solution Structure

```text
FixItHub/
├── src/
│   ├── FixItHub.Domain/              # Entities, enums, domain rules (no UI/HTTP dependencies)
│   ├── FixItHub.Application/         # Focused interfaces (SRP/ISP/DIP)
│   ├── FixItHub.Contracts/           # Shared request/response DTOs
│   ├── FixItHub.Infrastructure/      # AppDbContext, Repositories, UnitOfWork, Identity, Seed, Migrations
│   ├── FixItHub.Presentation.Api/    # ASP.NET Core Web API, JWT auth, Swagger, Controllers
│   └── FixItHub.Presentation.Client/ # .NET MAUI Blazor Hybrid app, SecureStorage, SQLite, Native Diagnostics
├── tests/
│   ├── FixItHub.UnitTests/           # xUnit domain/workflow/report/category tests
│   └── FixItHub.IntegrationTests/    # xUnit WebApplicationFactory auth/authz/sync tests
├── docs/
│   ├── architecture.md
│   ├── database-schema.md
│   ├── api-reference.md
│   ├── security.md
│   └── demonstration-checklist.md
├── README.md
├── README.pdf
└── FixItHub.slnx
```

## 3. Prerequisites & Setup

- **.NET SDK:** 10.0+ (`dotnet workload install maui`)
- **Database:** SQL Server / LocalDB (configured in `appsettings.json`) or SQLite (`appsettings.Development.json` uses `Data Source=FixItHub_Dev.db` for zero-setup local execution).
- **EF Core CLI:** `dotnet tool install --global dotnet-ef`

### Database Initialization & Migrations
```powershell
dotnet ef database update --project src/FixItHub.Infrastructure --startup-project src/FixItHub.Presentation.Api
```
The API also runs `await db.Database.MigrateAsync()` and `DatabaseSeeder.SeedAsync(...)` automatically on startup in Development.

### Seeded Demo Accounts (Development Only)
| Role | Email | Password |
|---|---|---|
| Coordinator | `coordinator@fixithub.local` | `Coord@1234!` |
| Technician (Plumbing) | `john.plumber@fixithub.local` | `Tech@1234!` |
| Technician (Electrical, HVAC) | `sara.electric@fixithub.local` | `Tech@1234!` |
| Resident 1 | `alice@fixithub.local` | `Resident@1234!` |
| Resident 2 | `bob@fixithub.local` | `Resident@1234!` |
| Resident 3 | `carol@fixithub.local` | `Resident@1234!` |

> **Security Note:** Real production secrets must be supplied via `dotnet user-secrets` or environment variables—never committed to Git.

## 4. Running the Application

1. **Start the API:**
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT="Development"
   dotnet run --project src/FixItHub.Presentation.Api/FixItHub.Presentation.Api.csproj --urls "http://localhost:5050"
   ```
   Swagger UI is available at `http://localhost:5050/swagger`.

2. **Start the MAUI Windows Client:**
   ```powershell
   dotnet run --project src/FixItHub.Presentation.Client/FixItHub.Presentation.Client.csproj -f net10.0-windows10.0.19041.0
   ```

## 5. Running Automated Tests

```powershell
dotnet test tests/FixItHub.UnitTests/FixItHub.UnitTests.csproj
dotnet test tests/FixItHub.IntegrationTests/FixItHub.IntegrationTests.csproj
```

## 6. Documentation

- [Architecture & SOLID Principles](docs/architecture.md)
- [Database Schema & Migrations](docs/database-schema.md)
- [API Reference](docs/api-reference.md)
- [Security & Token Lifecycle](docs/security.md)
- [Demonstration Checklist](docs/demonstration-checklist.md)
