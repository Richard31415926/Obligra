# Obligra

Obligra is a full-stack enterprise contract obligation tracking platform built for legal, procurement, vendor management, finance, and compliance teams.

It is intentionally not a document repository and not a basic contract CRUD dashboard. The product models contracts as operational commitments with owners, due logic, recurring cycles, evidence requirements, review gates, renewal exposure, service credit risk, and audit-grade history.

## Why Obligra Exists

Most contract systems stop at metadata, PDFs, and reminders. Real enterprise obligation work still leaks into spreadsheets, inboxes, and ad hoc tasking.

Obligra closes that gap by giving teams a system of record for:
- what must be done under a contract
- who owns it
- when it is due
- what evidence is required
- whether an exception was approved
- whether a renewal deadline is becoming risky
- what changed, by whom, and when

## Product Highlights

- Dual-surface product architecture
  - `Operations Workspace` for day-to-day execution
  - `Management / Oversight Console` for portfolio risk and governance
- Server-enforced workflow logic
  - contract activation
  - evidence submission and review
  - extension and waiver approvals
  - recurring obligation cycle generation
  - dependency-aware status progression
  - renewal risk handling
- Rich relational enterprise model with contracts, versions, documents, obligations, cycles, evidence, exceptions, renewals, notifications, comments, and audit logs
- JWT access token + refresh token authentication
- Backend permission enforcement with role-aware frontend navigation
- Server-side pagination, filtering, sorting, search, and CSV export on data-heavy screens
- Structured logging, health checks, consistent error handling, and persisted auditability
- Dockerized local stack with PostgreSQL and Redis
- Workflow-focused backend tests and browser smoke coverage

## Seeded Demo Portfolio

The local seed now produces a denser, more presentation-ready enterprise sample:
- `10` counterparties across vendor, customer, and partner relationships
- `10` contracts across draft, pending approval, and active states
- `21` obligations spanning `10` obligation categories
- `13` tracked obligation cycles across monthly, quarterly, and annual cadences
- `10` evidence submissions across pending, approved, and rejected review states
- `6` exception requests with approved, rejected, and pending decisions
- `8` renewal records and `5` recorded renewal reviews
- `8` service credit / breach exposure events across a six-month trend window
- `8` notifications and `20` audit log events for visible operational history

## Screenshots

### Login

![Obligra Login](docs/screenshots/login.png)

### Management Risk Dashboard

![Obligra Oversight Dashboard](docs/screenshots/oversight-dashboard.png)

### Operations Workboard

![Obligra Operations Workboard](docs/screenshots/operations-workboard.png)

### Contract Portfolio

![Obligra Contract Portfolio](docs/screenshots/contracts-portfolio.png)

### Contract Detail

![Obligra Contract Detail](docs/screenshots/contract-detail.png)

### Obligation Detail

![Obligra Obligation Detail](docs/screenshots/obligation-detail.png)

### Evidence Review Workspace

![Obligra Evidence Review Workspace](docs/screenshots/evidence-review.png)

## Core Product Surfaces

### Operations Workspace
Primary users:
- Contract Owner
- Obligation Owner
- Reviewer
- Operational managers

Primary capabilities:
- obligation queue management
- owner-driven status updates
- evidence submission
- exception requests
- recurring cycle visibility
- notifications and renewal worklists

Primary routes:
- `/operations`
- `/operations/contracts`
- `/operations/contracts/[id]`
- `/operations/obligations`
- `/operations/obligations/[id]`
- `/operations/evidence`
- `/operations/renewals`
- `/operations/notifications`

### Management / Oversight Console
Primary users:
- Platform Admin
- Legal Manager
- Procurement Manager
- Read-only Auditor

Primary capabilities:
- risk dashboarding
- evidence review backlog
- exception decisioning
- renewal governance
- audit trail visibility

Primary routes:
- `/oversight`
- `/oversight/evidence-reviews`
- `/oversight/exceptions`
- `/oversight/renewals`
- `/oversight/audit`

## Roles Implemented

- `PLATFORM_ADMIN`
- `LEGAL_MANAGER`
- `PROCUREMENT_MANAGER`
- `CONTRACT_OWNER`
- `OBLIGATION_OWNER`
- `REVIEWER`
- `READ_ONLY_AUDITOR`

Authorization is enforced on the backend. The frontend only reflects those access rules.

## Domain Model

Key entities implemented:
- users, roles, permissions, user_roles, role_permissions, refresh_tokens
- counterparties
- contracts, contract_versions, contract_documents, contract_parties
- obligations, obligation_dependencies, obligation_assignments, obligation_cycles
- milestones
- evidence_submissions, evidence_reviews
- exception_requests
- renewal_records, renewal_reviews
- service_credit_events
- notifications
- comments
- audit_logs
- tags, contract_tags
- feature_flags

## Major Workflow Coverage

### 1. Contract activation
- Draft or pending contract is reviewed
- Activation notes are captured
- Linked obligations become operationally active
- Recurring cycles are initialized
- Audit history is written

### 2. Obligation completion with evidence
- Obligation owner submits evidence
- Reviewer approves or rejects
- Approved evidence can satisfy the obligation or cycle
- Rejected evidence returns the item to remediation flow

### 3. Exception request workflow
- Owner requests extension or waiver
- Manager reviews request context
- Approved decisions update due logic or waiver state
- Rejected decisions retain original obligation pressure

### 4. Recurring obligation handling
- Monthly, quarterly, and annual cycles are projected server-side
- Each cycle carries its own due date and status
- Satisfying one cycle does not close the parent recurring obligation forever

### 5. Renewal risk handling
- Notice windows are tracked explicitly
- Ownership and negotiation status are recorded
- Risk notes and reviews are persisted
- Dashboard surfaces expose notice pressure and renewal posture

### 6. Breach and service credit visibility
- Service credit events are linked to contracts and obligations
- Financial exposure is visible in contract detail and management views
- Portfolio dashboard surfaces concentration and trend

## Architecture

```mermaid
flowchart LR
  subgraph Users[Enterprise Users]
    U1[Platform Admin]
    U2[Legal and Procurement Managers]
    U3[Contract and Obligation Owners]
    U4[Reviewers and Auditors]
  end

  subgraph Web[Next.js Web App]
    W1[Operations Workspace]
    W2[Oversight Console]
    W3[TanStack Query and Table]
    W4[Auth Context and Route Guards]
  end

  subgraph API[ASP.NET Core Web API]
    A1[JWT and Refresh Auth]
    A2[Contract and Obligation Modules]
    A3[Evidence, Exception, Renewal Workflows]
    A4[Dashboard, Notification, Audit Modules]
    A5[Validation, Middleware, Problem Details]
  end

  subgraph Data[Platform Data Layer]
    D1[(PostgreSQL)]
    D2[(Redis)]
    D3[EF Core and Migrations]
    D4[Serilog Structured Logging]
  end

  U1 --> W2
  U2 --> W2
  U3 --> W1
  U4 --> W1

  W1 --> W3
  W2 --> W3
  W3 --> W4
  W4 --> A1
  W3 --> A2
  W3 --> A3
  W3 --> A4

  A1 --> D3
  A2 --> D3
  A3 --> D3
  A4 --> D3
  D3 --> D1
  API --> D2
  API --> D4
```

Source: [diagrams/architecture.mmd](diagrams/architecture.mmd)

## ER Diagram

```mermaid
erDiagram
  USERS ||--o{ USER_ROLES : has
  ROLES ||--o{ USER_ROLES : assigns
  ROLES ||--o{ ROLE_PERMISSIONS : grants
  PERMISSIONS ||--o{ ROLE_PERMISSIONS : maps

  COUNTERPARTIES ||--o{ CONTRACTS : linked_to
  USERS ||--o{ CONTRACTS : owns
  CONTRACTS ||--o{ CONTRACT_VERSIONS : versions
  CONTRACTS ||--o{ CONTRACT_DOCUMENTS : documents
  CONTRACTS ||--o{ CONTRACT_TAGS : tagged
  TAGS ||--o{ CONTRACT_TAGS : maps

  CONTRACTS ||--o{ OBLIGATIONS : contains
  OBLIGATIONS ||--o{ OBLIGATION_CYCLES : generates
  OBLIGATIONS ||--o{ OBLIGATION_ASSIGNMENTS : assigns
  OBLIGATIONS ||--o{ OBLIGATION_DEPENDENCIES : depends_on

  OBLIGATIONS ||--o{ EVIDENCE_SUBMISSIONS : requires
  EVIDENCE_SUBMISSIONS ||--o{ EVIDENCE_REVIEWS : reviewed_by

  OBLIGATIONS ||--o{ EXCEPTION_REQUESTS : requested_for

  CONTRACTS ||--o{ RENEWAL_RECORDS : governs
  RENEWAL_RECORDS ||--o{ RENEWAL_REVIEWS : reviewed_in

  CONTRACTS ||--o{ SERVICE_CREDIT_EVENTS : exposes
  USERS ||--o{ NOTIFICATIONS : receives
  USERS ||--o{ AUDIT_LOGS : performs
```

Source: [diagrams/erd.mmd](diagrams/erd.mmd)

## Tech Stack

### Backend
- .NET 10
- ASP.NET Core Web API
- C#
- Entity Framework Core
- PostgreSQL
- Redis
- JWT access + refresh tokens
- FluentValidation
- OpenAPI / Swagger
- Serilog
- xUnit
- Testcontainers for .NET

### Frontend
- Next.js App Router
- React
- TypeScript
- Tailwind CSS
- shadcn-style UI primitives
- TanStack Query
- TanStack Table
- Recharts
- Zod
- React Hook Form

### Infrastructure / DX
- Docker and Docker Compose
- GitHub Actions CI
- Mermaid diagrams
- Seeded demo data
- Environment variable templates

## API Surface

Main route groups:
- `/api/auth`
- `/api/contracts`
- `/api/obligations`
- `/api/evidence`
- `/api/exceptions`
- `/api/renewals`
- `/api/notifications`
- `/api/admin`
- `/api/audit`
- `/api/dashboard`

Swagger is available in local development at `/swagger` on the API host.

## Demo Accounts

Password for all demo accounts: `Obligra!2026`

| Role | Email |
|---|---|
| PLATFORM_ADMIN | `admin@obligra.demo` |
| LEGAL_MANAGER | `legal.manager@obligra.demo` |
| PROCUREMENT_MANAGER | `procurement.manager@obligra.demo` |
| CONTRACT_OWNER | `contract.owner@obligra.demo` |
| OBLIGATION_OWNER | `obligation.owner@obligra.demo` |
| REVIEWER | `reviewer@obligra.demo` |
| READ_ONLY_AUDITOR | `auditor@obligra.demo` |

## Environment Variables

### Root `.env`
Start from [.env.example](.env.example).

| Variable | Purpose | Default |
|---|---|---|
| `COMPOSE_PROJECT_NAME` | Compose namespace | `obligra` |
| `POSTGRES_DB` | PostgreSQL database | `obligra` |
| `POSTGRES_USER` | PostgreSQL username | `obligra` |
| `POSTGRES_PASSWORD` | PostgreSQL password | `obligra_dev_password` |
| `POSTGRES_PORT` | Host PostgreSQL port | `5432` |
| `REDIS_PORT` | Host Redis port | `6379` |
| `API_PORT` | Host API port | `8080` |
| `WEB_PORT` | Host web port | `3000` |
| `JWT_ISSUER` | JWT issuer | `obligra-api` |
| `JWT_AUDIENCE` | JWT audience | `obligra-web` |
| `JWT_SIGNING_KEY` | JWT signing secret | `please-change-this-to-a-long-random-secret` |

### Backend local env
Start from [backend/src/Obligra.Api/.env.example](backend/src/Obligra.Api/.env.example)

### Frontend local env
Start from [frontend/apps/web/.env.example](frontend/apps/web/.env.example)

## Local Setup

### Option A: Full Docker stack

```bash
cp .env.example .env
docker compose up --build
```

Default services:
- Web: `http://localhost:3000`
- API: `http://localhost:8080`
- Swagger: `http://localhost:8080/swagger`
- Health: `http://localhost:8080/health`

If those ports are already taken on your machine, change them in `.env` before starting.

### Option B: Backend and frontend separately

Prerequisites:
- .NET 10 SDK
- Node.js 22+
- PostgreSQL 17
- Redis 7

1. Start infrastructure:
```bash
docker compose up -d postgres redis
```

2. Run the API:
```bash
cd backend/src/Obligra.Api
cp .env.example .env
dotnet restore
dotnet run
```

3. Run the web app:
```bash
cd frontend/apps/web
cp .env.example .env.local
npm ci
npm run dev
```

## Testing

### Backend

```bash
dotnet test backend/tests/Obligra.Api.Tests/Obligra.Api.Tests.csproj
```

If your host machine does not have the .NET 10 SDK installed:

```bash
docker run --rm -v "$PWD":/workspace -w /workspace mcr.microsoft.com/dotnet/sdk:10.0-preview \
  dotnet test backend/tests/Obligra.Api.Tests/Obligra.Api.Tests.csproj
```

### Frontend

```bash
cd frontend/apps/web
npm run lint
npm run build
npm run test:e2e
```

## CI

Workflow file: [.github/workflows/ci.yml](.github/workflows/ci.yml)

CI covers:
- backend restore, build, test
- frontend install, lint, build

## Engineering Decisions and Tradeoffs

- Workflow-first modeling over upload-first modeling
  - obligations, cycles, evidence reviews, exceptions, and renewals are first-class operational records.
- Strict backend state transitions
  - critical workflow rules are enforced server-side, not only in frontend state.
- Permission checks live in the API
  - role-aware navigation in the UI is only a convenience layer.
- Auditability over minimalism
  - timelines, comments, decisions, and audit records are persisted intentionally.
- Pragmatic recurrence support
  - monthly, quarterly, and annual cycle generation are implemented deeply enough for real operational demos without introducing scheduler sprawl.
- Docker-first local setup
  - the stack is easy to run and demo, but still preserves realistic service boundaries.

## Remaining Limitations

- File uploads are modeled as evidence metadata and URIs rather than full object storage integration.
- Reminder scheduling and recurring background jobs are synchronous/product-demo oriented rather than handled by a dedicated worker service.
- Frontend component tests are light compared to backend workflow coverage.
- The project uses .NET 10 preview to match the requested stack, so local SDK availability can vary by machine.

## Future Improvements

- Background worker for scheduled reminders, cycle generation, and renewal recalculation
- SSO / SAML / SCIM support for enterprise identity integration
- Signed object storage uploads for documents and evidence
- Saved filters, team-specific views, and user preference persistence
- Advanced dependency graph visualization and critical path simulation
- Expanded browser test coverage for end-to-end business workflows
- OpenTelemetry tracing and richer operational observability

## Repository Structure

```text
.
├── backend
│   ├── src/Obligra.Api
│   └── tests/Obligra.Api.Tests
├── frontend
│   └── apps/web
├── diagrams
│   ├── architecture.mmd
│   └── erd.mmd
├── docs
│   ├── previews
│   └── screenshots
├── docker-compose.yml
└── .github/workflows/ci.yml
```
