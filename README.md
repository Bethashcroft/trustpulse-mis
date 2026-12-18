# TrustPulse — Multi-Academy Trust (MAT) Attendance & Behaviour MIS

**[Try the live interactive demo &rarr;](https://bethashcroft.github.io/trustpulse-mis/)**

A full-stack **.NET 10 + React/TypeScript + PostgreSQL** Management Information System vertical slice for a fictional UK Multi-Academy Trust (**Thames Valley Academies Trust**: *Oakwood Academy*, *Brampton High*, and *Riverside College*).

Built to demonstrate production-minded full-stack .NET engineering: server-enforced multi-school/class RBAC, UK DfE attendance register bulk upserts, behaviour & safeguarding incident workflows, atomic audit logging, SQL-aggregated persistent-absence analytics, and real PostgreSQL integration tests via Testcontainers.

---

## Screenshots

### Trust & School Analytics Dashboard
![TrustPulse Dashboard](docs/screenshots/dashboard.png)

### UK DfE Attendance Register
![TrustPulse Attendance Register](docs/screenshots/register.png)

### Immutable Audit Trail & Demo Role Sign-In
| Audit Trail | One-Click RBAC Demo Sign-In |
| :---: | :---: |
| ![TrustPulse Audit Trail](docs/screenshots/audit-trail.png) | ![TrustPulse Sign-In](docs/screenshots/login.png) |

---

## Quick Start (One Command)

```bash
docker compose up --build
```

- **Web App:** `http://localhost:5081`
- **API & Health:** `http://localhost:5080/health`

### Demo Staff Accounts (Password: `TrustPulse2026!`)

| Persona | Email | Role | Server-Enforced Scope |
| :--- | :--- | :--- | :--- |
| Eleanor Shaw | `trust.admin@tvat.org.uk` | `TrustAdmin` | All 3 schools, Trust comparisons, Audit Trail |
| David Patel | `admin@oakwood.tvat.org.uk` | `SchoolAdmin` | Oakwood Academy only (all classes + Audit Trail) |
| Sarah Clarke | `s.clarke@oakwood.tvat.org.uk` | `Teacher` | Oakwood `9A Maths` & `10B Maths` only (no Audit Trail / Delete) |

*(One-click demo buttons are built into the sign-in screen so you can switch roles and verify RBAC boundaries immediately.)*

---

## Key Features

- **Server-Side Multi-Tenant RBAC:** Role and `school_id` JWT claims are enforced server-side in `TenantAccessService`. Cross-school queries, unowned classes, or restricted mutations return `403 Forbidden` regardless of client input.
- **UK DfE Attendance Registers (`GET`/`PUT /api/registers`):** Supports official AM/PM codes (`/`, `\`, `L`, `I`, `M`, `U`, `O`, `N`), session-aware code validation, single-transaction bulk upserts backed by a unique `(student_id, date, session)` index, and automatic amendment auditing.
- **Behaviour & Safeguarding Log (`/api/incidents`):** Full CRUD lifecycle (`Open` → `Reviewed` → `Resolved`, plus role-gated deletion) with atomic `AuditEvent` logging in the same EF Core transaction.
- **SQL-Aggregated Analytics (`/api/analytics/summary`):** Computes overall attendance %, 6-week trends, Trust school comparisons, and `< 90%` persistent-absence pupil alerts directly via SQL-translated aggregates (no N+1 queries).
- **Immutable Audit Trail (`/api/audit-events`):** Captures every register amendment (including `previousCode` → `newCode`) and incident mutation for `SchoolAdmin` and `TrustAdmin`.

---

## Tech Stack

- **Backend:** `.NET 10`, ASP.NET Core Minimal APIs, EF Core 10, Npgsql, JWT Bearer Auth, `ProblemDetails`, Central Package Management, `TreatWarningsAsErrors`, `NuGetAudit`
- **Database:** PostgreSQL 16
- **Frontend:** React 19, TypeScript (strict), Vite, Vitest + Testing Library
- **Testing & CI:** xUnit, `WebApplicationFactory<Program>`, `Testcontainers.PostgreSql`, GitHub Actions (`.github/workflows/ci.yml`)

---

## Local Development (Without Docker for API/Web)

1. Start PostgreSQL (or skip this step and pass `--Database:Provider=InMemory` in step 2 for a zero-Docker demo):
   ```bash
   docker compose up -d db
   ```
2. Run the API (starts in `Development` on `http://localhost:5080`):
   ```bash
   dotnet run --project src/TrustPulse.Api
   # Or without Docker/Postgres:
   dotnet run --project src/TrustPulse.Api -- --Database:Provider=InMemory
   ```
3. Run the React dev server (proxies `/api` to `localhost:5080`):
   ```bash
   npm --prefix src/web install
   npm --prefix src/web run dev
   ```

## Running Tests

```bash
# Backend integration tests (spins up an ephemeral Postgres 16 container via Testcontainers)
dotnet test TrustPulse.slnx

# Or run the full backend suite without Docker (opt-in EF Core InMemory provider)
$env:TRUSTPULSE_TEST_DB="inmemory"; dotnet test TrustPulse.slnx

# Frontend typecheck, unit tests & production build
npm --prefix src/web run typecheck
npm --prefix src/web test
npm --prefix src/web run build
```

See [`docs/ENGINEERING_NOTES.md`](docs/ENGINEERING_NOTES.md) for architecture decisions, RBAC design, and trade-offs.
