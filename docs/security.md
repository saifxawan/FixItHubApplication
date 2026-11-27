# FixItHub — Security Architecture

1. **ASP.NET Core Identity**: Password hashing, user/role management, and unique email enforcement. No second password store.
2. **JWT Access Tokens**: Short-lived (15 min default) HMAC-SHA256 signed tokens validated for issuer, audience, lifetime, and signing key.
3. **Refresh Token Rotation**:
   - Opaque 64-byte random tokens generated via `RandomNumberGenerator`.
   - Only SHA-256 hashes (`TokenHash`) are persisted in `RefreshTokens`.
   - Rotating a token revokes the old token (`RevokedAtUtc`) and links `ReplacementTokenId`.
   - Replaying a revoked or expired token returns `401 Unauthorized`.
4. **Client Token Storage & Refresh Handler**:
   - MAUI `SecureStorage` stores tokens (with `Preferences` fallback if unpackaged Windows throws).
   - `AuthHttpMessageHandler` uses `SemaphoreSlim(1, 1)` to prevent concurrent refresh races, clones request content bytes before replay, skips public auth endpoints, and clears session on failed refresh.
5. **Server-Side Authorization**:
   - Role attributes (`[Authorize(Roles = "...")]`) + ownership checks (`ResidentId == UserId`, `AssignedTechnician.ApplicationUserId == UserId`).
   - Public `/api/auth/register` always assigns only `Resident`.
6. **Configuration Hygiene**: Real secrets are excluded from source control; `appsettings.json` contains placeholder values overridden via User Secrets or environment variables in production.
