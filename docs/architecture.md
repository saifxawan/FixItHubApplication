# FixItHub — Architecture & SOLID Design

## 1. Multi-Tier Clean Architecture

```
+-------------------------------------------------------------------+
|                     Presentation Layer                            |
|  FixItHub.Presentation.Api      FixItHub.Presentation.Client      |
|  (ASP.NET Core Web API)         (.NET MAUI Blazor Hybrid + SQLite)|
+-------------------+-----------------------------+-----------------+
                    |                             |
                    v                             v
+-------------------------------------------------------------------+
|                  FixItHub.Contracts                               |
|  Auth, Categories, Technicians, Requests, Reports, Sync DTOs      |
+-------------------------------------------------------------------+
                    ^                             ^
                    |                             |
+-------------------------------------------------------------------+
|                  FixItHub.Application                             |
|  Focused Interfaces (IAuthService, IRequestReader, IUnitOfWork,   |
|  IRequestWorkflow, ICategoryService, ITechnicianService, etc.)    |
+-------------------------------------------------------------------+
                    ^
                    |
+-------------------------------------------------------------------+
|                  FixItHub.Infrastructure                          |
|  AppDbContext, Repositories, UnitOfWork, Identity, JWT, Seeder    |
+-------------------------------------------------------------------+
                    ^
                    |
+-------------------------------------------------------------------+
|                  FixItHub.Domain                                  |
|  Entities (ApplicationUser, MaintenanceRequest, etc.) & Enums     |
+-------------------------------------------------------------------+
```

## 2. Five SOLID Principles in FixItHub

1. **Single Responsibility Principle (SRP)**
   - `AuthService` (`src/FixItHub.Infrastructure/Services/AuthService.cs`) handles registration, login, JWT generation, and refresh-token rotation.
   - `RequestWorkflowService` (`src/FixItHub.Infrastructure/Services/RequestWorkflowService.cs`) handles request lifecycle transitions.
   - `RequestRepository` (`src/FixItHub.Infrastructure/Repositories/RequestRepository.cs`) encapsulates EF Core data access for `MaintenanceRequest`.
   - `LocalSyncService` (`src/FixItHub.Presentation.Client/Services/LocalSyncService.cs`) manages client-side SQLite caching and queue synchronization.
   - Razor components (`Components/Pages/*.razor` and `Components/Shared/*.razor`) handle UI rendering only.

2. **Open/Closed Principle (OCP)**
   - `IRequestReader` (`src/FixItHub.Application/Interfaces/IRequestReader.cs`) defines the read contract.
   - `RequestReaderService` (server EF Core), `ApiRequestReader` (client online HTTP), and `CachedRequestReader` (client offline SQLite) all extend the system without modifying consumers.

3. **Liskov Substitution Principle (LSP)**
   - `ApiRequestReader` and `CachedRequestReader` (`src/FixItHub.Presentation.Client/Services/RequestReaders.cs`) both implement `IRequestReader` and return identical `RequestSummaryResponse` and `RequestDetailResponse` DTO contracts.

4. **Interface Segregation Principle (ISP)**
   - Read-only consumers depend only on `IRequestReader` or `IReportService`, while mutation workflows depend on `IRequestWorkflow`, `ICategoryService`, `ITechnicianService`, `IWorkUpdateService`, and `ISyncQueue`.

5. **Dependency Inversion Principle (DIP)**
   - All services and repositories are injected via constructors using interfaces.
   - API composition root: `src/FixItHub.Presentation.Api/Program.cs`.
   - MAUI client composition root: `src/FixItHub.Presentation.Client/MauiProgram.cs`.
