# FixItHub — REST API Reference

Base URL (Development): `http://localhost:5050`  
Swagger UI: `http://localhost:5050/swagger`

## Authentication (`/api/auth`)
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | Anonymous | Public Resident registration (assigns `Resident` role only) |
| POST | `/api/auth/login` | Anonymous | Returns JWT `AccessToken`, opaque `RefreshToken`, expiry, and `User` |
| POST | `/api/auth/refresh` | Anonymous | Rotates refresh token; rejects expired/revoked tokens with `401` |
| POST | `/api/auth/logout` | Bearer | Revokes current refresh token (`204 No Content`) |
| GET | `/api/auth/me` | Bearer | Returns current authenticated user info |

## Categories (`/api/categories`)
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| GET | `/api/categories` | Bearer | List/filter categories (`NameSearch`, `IsActive`) |
| GET | `/api/categories/{id}` | Bearer | Get category by ID |
| POST | `/api/categories` | Coordinator | Create category (`409` on duplicate case-insensitive name) |
| PUT | `/api/categories/{id}` | Coordinator | Update category |
| DELETE | `/api/categories/{id}` | Coordinator | Delete category (`409` if referenced by requests) |
| PATCH | `/api/categories/{id}/activation` | Coordinator | Activate/deactivate category |

## Technicians (`/api/technicians`)
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| GET | `/api/technicians` | Coordinator | Filter by `NameSearch`, `CategoryId`, `IsAvailable` |
| GET | `/api/technicians/{id}` | Coordinator | Get technician details |
| PUT | `/api/technicians/{id}` | Coordinator | Edit display name, phone, availability |
| PUT | `/api/technicians/{id}/categories` | Coordinator | Assign/remove service-category skills |
| GET | `/api/technicians/eligible` | Coordinator | List available technicians with skill for `categoryId` |

## Maintenance Requests (`/api/requests`)
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| GET | `/api/requests` | Bearer | Role-scoped list with API-side filters |
| GET | `/api/requests/{id}` | Bearer | Role/ownership-checked details (`403` if unauthorized) |
| POST | `/api/requests` | Resident | Create request (`Submitted`) |
| PUT | `/api/requests/{id}` | Resident | Edit own `Submitted` request |
| POST | `/api/requests/{id}/cancel` | Resident | Cancel own `Submitted` request (`409` otherwise) |
| POST | `/api/requests/{id}/assign` | Coordinator | Assign eligible technician (`Submitted` -> `Assigned`) |
| POST | `/api/requests/{id}/start` | Technician | Start work (`Assigned` -> `InProgress`) |
| POST | `/api/requests/{id}/complete` | Technician | Atomic completion (`InProgress` -> `Completed`) |
| GET | `/api/requests/{id}/updates` | Bearer | Ordered work history (`403` if not owner/assigned/coordinator) |
| POST | `/api/requests/{id}/updates` | Technician | Add work update (`InProgress` only, `MinutesSpent >= 0`) |

## Reports (`/api/reports`) & Sync (`/api/sync`)
| Method | Endpoint | Auth | Description |
|---|---|---|---|
| GET | `/api/reports/overview` | Coordinator | Total, status counts, and total minutes |
| GET | `/api/reports/categories` | Coordinator | Total & completed requests per category |
| GET | `/api/reports/technicians` | Coordinator | Completed requests & total minutes per technician |
| POST | `/api/sync/operations` | Bearer | Idempotent offline batch replay (`ProcessedOperation`) |
