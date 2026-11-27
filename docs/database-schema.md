# FixItHub — Database Schema & Relationships

## Entity-Relationship Diagram (Server)

```mermaid
erDiagram
    ApplicationUser ||--o{ MaintenanceRequest : "submits (ResidentId)"
    ApplicationUser ||--o| TechnicianProfile : "has optional"
    ApplicationUser ||--o{ WorkUpdate : "authors (AuthorId)"
    ApplicationUser ||--o{ RefreshToken : "owns (UserId)"
    TechnicianProfile ||--o{ MaintenanceRequest : "assigned to"
    TechnicianProfile ||--o{ TechnicianCategory : "has skills"
    ServiceCategory ||--o{ TechnicianCategory : "mapped to"
    ServiceCategory ||--o{ MaintenanceRequest : "categorizes"
    MaintenanceRequest ||--o{ WorkUpdate : "contains"
    RefreshToken ||--o| RefreshToken : "replaces (ReplacementTokenId)"
```

## Entities & Constraints

- **ApplicationUser** (`IdentityUser`): `DisplayName`, `CreatedAtUtc`, `UpdatedAtUtc`.
- **TechnicianProfile**: `Id`, `ApplicationUserId` (unique FK), `IsAvailable`.
- **ServiceCategory**: `Id`, `Name`, `NormalizedName` (unique index for case-insensitive uniqueness), `Description`, `IsActive`.
- **TechnicianCategory**: Explicit join entity with composite PK `(TechnicianProfileId, ServiceCategoryId)` and `AssignedAtUtc`.
- **MaintenanceRequest**: `Id` (GUID), `ResidentId` (Restrict delete), `TechnicianProfileId` (nullable, SetNull delete), `CategoryId` (Restrict delete), `Title`, `Description`, `Location`, `Priority`, `Status`, `CreatedAtUtc`, `UpdatedAtUtc`, `CompletedAtUtc`, `CompletionSummary`.
- **WorkUpdate**: `Id`, `RequestId` (Cascade), `AuthorId` (Restrict), `Note`, `MinutesSpent`, `CreatedAtUtc`.
- **RefreshToken**: `Id`, `UserId`, `TokenHash` (unique index), `ExpiresAtUtc`, `CreatedAtUtc`, `RevokedAtUtc`, `ReplacementTokenId`.
- **ProcessedOperation**: `Id`, `OperationId` (unique index for idempotency), `OwnerUserId`, `OperationType`, `ResultPayload`, `ProcessedAtUtc`.

## Client-Side SQLite Models (`FixItHub.Presentation.Client`)

- `CachedRequestSummary` (partitioned by `OwnerUserId`)
- `CachedRequestDetail` (partitioned by `OwnerUserId`)
- `CachedCategory`
- `SyncQueueItem` (`OperationId`, `OwnerUserId`, `OperationType`, `Payload`, `CreatedAtUtc`, `RetryCount`, `SyncStatus`, `LastError`)
- `LocalSyncMetadata` (`OwnerUserId`, `LastSynchronizedAtUtc`)

## Migrations

1. `20261124184824_InitialCreate` — Initial schema with Identity, domain tables, indexes, and constraints.
2. `AddTechnicianCategoryRelationship` — Explicit relationship migration on `TechnicianCategory` adding `AssignedAtUtc`.
