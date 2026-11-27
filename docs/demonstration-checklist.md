# FixItHub — Demonstration Checklist

1. **Register Resident & Login**: Open `/register`, create account, verify Resident role on `/dashboard`.
2. **Blocked Cross-Resident Access**: Create request as Alice, attempt `GET /api/requests/{id}` as Bob -> `403 Forbidden`.
3. **Category CRUD & Deactivation**: On `/coordinator/categories`, create, edit, deactivate, and attempt deleting a referenced category (blocked with `409 Conflict`).
4. **Technician Skills & Search**: On `/coordinator/technicians`, toggle skills/availability and filter by name, category, and availability.
5. **Request Creation & Assignment**: Create request as Resident; reject unavailable/unskilled technician; assign eligible technician (`Submitted` -> `Assigned`).
6. **Technician Work & Atomic Completion**: Sign in as assigned Technician, Start Work (`InProgress`), add work update, and Complete Work with summary (`Completed`).
7. **Coordinator Reports**: View `/coordinator/reports` and verify counts match database records (only `Completed` counted as completed).
8. **Access Token Refresh & Failed Refresh**: Let access token expire -> `AuthHttpMessageHandler` refreshes once and replays; revoke refresh token -> returns to `/login`.
9. **Offline Draft & Idempotent Sync**: Go offline, create draft on `/resident/requests/new`, restart client, go online, open `/sync`, click **Sync Now**, replay same `OperationId` -> no duplicate created.
10. **Stale Note Conflict & User Isolation**: Queue offline Technician note for a `Completed` request -> marked `Conflict` on sync. Logout and log in as another user -> prior user's cache and queue remain hidden.
11. **Native MAUI Diagnostics**: Click **Diagnostics** in top bar or nav menu -> native `DiagnosticsPage` opens; click **Return to FixItHub** to return.
