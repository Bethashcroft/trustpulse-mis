# Engineering Notes & Architecture Trade-Offs

## 1. Multi-School & Class RBAC Model

In a Multi-Academy Trust MIS, hiding UI controls is never sufficient—every endpoint must enforce scope server-side:

- **JWT claims:** `sub` (UserId), `role` (`TrustAdmin`, `SchoolAdmin`, `Teacher`), and `school_id` (nullable for `TrustAdmin`).
- **Centralised scoping (`TenantAccessService`):**
  - `ResolveSchoolScope(user, requestedSchoolId)` rejects any cross-school query parameter from non-`TrustAdmin` users with `403 Forbidden` rather than silently ignoring it.
  - `CanAccessClass` and `CanAccessStudent` enforce class ownership for `Teacher` users so Teacher A at Oakwood Academy cannot view or amend Teacher B's class (`8C English`) in the same school.
  - Destructive actions (`DELETE /api/incidents/{id}`) and governance views (`GET /api/audit-events`) are restricted to `SchoolAdmin` and `TrustAdmin`.
- **Verification:** `RbacAndIsolationTests` runs end-to-end HTTP requests against a real PostgreSQL 16 database (`Testcontainers.PostgreSql`) to verify every `401` and `403` boundary.

## 2. Database Integrity & Attendance Idempotency

- **Unique constraint:** `attendance_marks` enforces a composite unique index on `(student_id, date, session)`. Re-submitting a register cannot create duplicate attendance marks for the same student and session.
- **Session-aware UK DfE validation:** `/` is valid only for `AM`, `\` is valid only for `PM`, and `L` counts as present in DfE attendance statistics while `I`, `M`, `U`, `O`, and `N` count as absent.
- **Atomic audit logging:** `AuditService.Record(...)` stages `AuditEvent` rows onto the same `AppDbContext` unit of work as the domain change, so either both the mutation and its audit record commit or neither does.

## 3. Analytics Query Design (Avoiding N+1)

Instead of loading raw `AttendanceMark` rows into memory (which scales poorly across full academic years), `AnalyticsEndpoints` uses SQL-translated `GroupBy` projections in PostgreSQL:

1. One aggregate query computes `(StudentId, TotalSessions, PresentSessions)` to derive overall attendance %, persistent-absence (`<90%`) alerts, and school comparisons.
2. A second aggregate query groups by `Date` to build the 6-week trend (~30 rows returned regardless of pupil count).

## 4. Build, Auth & Supply-Chain Hardening

- `Directory.Build.props` enables `Nullable`, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, and `NuGetAudit` (`all` transitive packages).
- `Directory.Packages.props` uses Central Package Management with transitive pinning (`CentralPackageTransitivePinningEnabled`) so vulnerable transitive dependencies fail restore immediately rather than shipping silently.
- `JwtBearerOptions` is configured lazily via `AddOptions<JwtBearerOptions>(...).Configure<IOptions<JwtOptions>>(...)` rather than binding `builder.Configuration` eagerly at startup—preventing a subtle configuration-ordering mismatch when environment variables, Key Vault, or `WebApplicationFactory` override `Jwt:SigningKey`.

## 5. Intentional MVP Boundaries

- **Password hashing** uses built-in PBKDF2-SHA256 (`100,000` iterations + random salt + `FixedTimeEquals`) to keep auth transparent with zero extra dependencies; production deployments would layer refresh-token rotation, lockout policies, or Entra ID / OIDC SSO.
- **Schema initialisation** uses `EnsureCreatedAsync` + deterministic idempotent seeding (`SeedData`) for effortless local/Docker evaluation; production rollouts would apply versioned EF Core SQL migrations in a dedicated deployment step.
