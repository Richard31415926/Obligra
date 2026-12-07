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
- Angular 22 reference client with signals, standalone components, lazy routes, reactive forms, guards, interceptors, and strict TypeScript
- AWS deployment reference with CloudFront, private S3, ECS Fargate, RDS, ElastiCache, SQS/DLQ, ECR, Secrets Manager, CDK, and GitHub OIDC
- Fixed-price shared Lightsail demo host with Caddy, Docker Compose, per-application database isolation, server-generated secrets, and multi-repository deployment support
- Transactional outbox delivery with AWS SQS and Azure Service Bus transport adapters
- Workflow-focused backend, frontend, infrastructure, and browser smoke coverage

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

### Angular / AWS Login

![Obligra Angular Login](docs/screenshots/angular-login.png)

### Angular Management Risk Dashboard

![Obligra Angular AWS Risk Dashboard](docs/screenshots/angular-aws-risk-dashboard.png)

### Angular Contract Portfolio

![Obligra Angular Contract Portfolio](docs/screenshots/angular-contract-portfolio.png)

### Angular Contract Detail

![Obligra Angular Contract Detail](docs/screenshots/angular-contract-detail.png)

### Angular Evidence Review Workspace

![Obligra Angular Evidence Review Workspace](docs/screenshots/angular-evidence-review.png)

The original Next.js implementation is retained as a second client and demonstrates the same permission and workflow API through a React stack.

### Next.js Operations Workboard

![Obligra Operations Workboard](docs/screenshots/operations-workboard.png)

### Next.js Obligation Detail

![Obligra Obligation Detail](docs/screenshots/obligation-detail.png)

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
- `/contracts`
- `/contracts/:id`
- `/obligations`
- `/obligations/:id`
- `/evidence`
- `/renewals`
- `/notifications`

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
- `/evidence`
- `/renewals`
- `/notifications`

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

## Production Reference Architecture

```mermaid
flowchart LR
  subgraph Users[Enterprise Users]
    U1[Platform Admin]
    U2[Legal and Procurement Managers]
    U3[Contract and Obligation Owners]
    U4[Reviewers and Auditors]
  end

  subgraph Edge[AWS Edge and Web]
    CF[CloudFront]
    S3[(Private S3 Angular assets)]
    CF --> S3
  end

  subgraph Web[Angular 22 Client]
    W1[Operations Workspace]
    W2[Oversight Console]
    W3[Signals and Reactive Forms]
    W4[JWT Interceptor and Route Guards]
  end

  subgraph API[ASP.NET Core Web API]
    A1[JWT and Refresh Auth]
    A2[Contract and Obligation Modules]
    A3[Evidence, Exception, Renewal Workflows]
    A4[Dashboard, Notification, Audit Modules]
    A5[Validation, Middleware, Problem Details]
  end

  subgraph AWS[AWS Application and Data Plane]
    ALB[Application Load Balancer]
    ECS[ECS Fargate]
    D1[(RDS PostgreSQL 17)]
    D2[(ElastiCache Redis 7)]
    SQS[SQS and DLQ]
    SEC[Secrets Manager]
    LOG[CloudWatch Logs]
  end

  U1 --> CF
  U2 --> CF
  U3 --> CF
  U4 --> CF
  CF --> W1
  CF --> W2
  W1 --> W3
  W2 --> W3
  W3 --> W4
  W4 --> CF
  CF --> ALB
  ALB --> ECS
  ECS --> A1
  ECS --> A2
  ECS --> A3
  ECS --> A4
  ECS --> A5
  ECS --> D1
  ECS --> D2
  ECS --> SQS
  ECS --> SEC
  ECS --> LOG
```

AWS source: [diagrams/aws-architecture.mmd](diagrams/aws-architecture.mmd). Application source: [diagrams/architecture.mmd](diagrams/architecture.mmd).

The production reference is intentionally separate from the [shared low-cost demo architecture](docs/shared-demo-host.md). Production demonstrates managed AWS service boundaries, scaling and failure isolation. The demo host demonstrates cost-aware operations by running multiple .NET, Java and TypeScript portfolio applications on one fixed-price Lightsail instance behind Caddy.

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

### Angular Frontend (AWS reference client)
- Angular 22
- Standalone components and lazy routes
- Signals and RxJS
- Strict TypeScript
- Reactive Forms
- Functional guards and HTTP interceptors
- SCSS design system

### Next.js Frontend (retained reference client)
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
- AWS CDK and CloudFormation
- ECS Fargate, ECR, RDS PostgreSQL, ElastiCache Redis
- CloudFront, private S3, Application Load Balancer
- SQS with dead-letter queue and Secrets Manager
- GitHub Actions OIDC deployment without static AWS keys
- Autoscaling, health checks, deployment circuit breaker, and CloudWatch logs
- Lightsail, Caddy, shared PostgreSQL/Redis, GHCR, hardened SSH deployment, and resource-limited multi-project Docker Compose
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

## Demo Access

The [hosted portfolio demo](https://obligra.13.238.47.134.sslip.io/login) uses individually provisioned accounts. Ask the project owner for access. The hosted demo does not publish passwords or permit business data changes.

**Local development only:** the example accounts below use `Obligra!2026` in the Development environment. This password is not valid on the hosted demo.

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
| `API_PORT` | Host API port | `8081` |
| `WEB_PORT` | Host web port | `3000` |
| `ANGULAR_PORT` | Host Angular port | `4200` |
| `JWT_ISSUER` | JWT issuer | `obligra-api` |
| `JWT_AUDIENCE` | JWT audience | `obligra-web` |
| `JWT_SIGNING_KEY` | JWT signing secret | `please-change-this-to-a-long-random-secret` |

### Backend local env
Start from [backend/src/Obligra.Api/.env.example](backend/src/Obligra.Api/.env.example)

### Next.js local env
Start from [frontend/apps/web/.env.example](frontend/apps/web/.env.example)

The Angular development server uses [frontend/apps/angular/proxy.conf.json](frontend/apps/angular/proxy.conf.json) to proxy `/api` and `/health` to the Docker API at `http://localhost:8081`.

## Local Setup

### Option A: Angular reference stack with Docker

```bash
cp .env.example .env
docker compose up --build postgres redis api angular
```

Default services:
- Angular: `http://localhost:4200`
- API: `http://localhost:8081`
- Swagger: `http://localhost:8081/swagger`
- Health: `http://localhost:8081/health`

The Angular Nginx container proxies `/api` and `/health` to the API service, so the browser uses one origin and avoids local CORS configuration drift.

To run the retained Next.js client as well:

```bash
docker compose up --build web
```

Next.js is then available at `http://localhost:3000`.

If those ports are already taken on your machine, change them in `.env` before starting.

### Option B: Backend and frontend separately

Prerequisites:
- .NET 10 SDK
- Node.js 24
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

3. Run the Angular app:
```bash
cd frontend/apps/angular
npm ci
npm start
```

For host-based Angular development, keep the checkout path free of `#` characters because Vite interprets them as URL fragments. The Docker workflow is unaffected.

4. Optionally run the Next.js app:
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
docker run --rm -v "$PWD":/workspace -w /workspace mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet test backend/tests/Obligra.Api.Tests/Obligra.Api.Tests.csproj
```

### Angular

```bash
cd frontend/apps/angular
npm ci
npm run build
npm test
```

### Next.js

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
- Next.js install, lint, build
- Angular production build and unit tests
- AWS CDK type-check, template assertions, and CloudFormation synthesis

## AWS Production Reference

AWS resources are defined in [infrastructure/aws](infrastructure/aws). The two-stack design separates long-lived networking/data resources from the deployable application plane:

- `Obligra-<stage>-Foundation`: VPC, security groups, RDS, Redis, SQS/DLQ, ECR, ECS cluster, and generated secrets
- `Obligra-<stage>-Application`: Fargate service, ALB, CloudFront, private web bucket, autoscaling, and logs

The [Manage AWS Demo workflow](.github/workflows/deploy-aws.yml) provides an on-demand `deploy` / `destroy` lifecycle. It authenticates through repository-scoped GitHub OIDC, builds the API image, deploys CDK stacks, publishes Angular assets, and removes all billable demo resources after an interview. Pushes run CI only and never create AWS infrastructure automatically. See the [AWS deployment runbook](docs/aws-deployment.md) for account bootstrap, environment setup, validation, security controls, cost guidance, and teardown.

## Shared Low-Cost Demo Host

The second CDK entry point provisions a retained Lightsail host shared by multiple portfolio repositories. The recommended 4 GB bundle is currently USD 24/month and includes compute, 80 GB SSD and a large transfer allowance. Caddy terminates HTTPS and routes subdomains; PostgreSQL and Redis are shared infrastructure but remain private, and each application receives separate database credentials generated on the host.

Obligra deploys through [.github/workflows/deploy-shared-demo.yml](.github/workflows/deploy-shared-demo.yml). The workflow builds multi-architecture .NET and Angular images, publishes them to GHCR, performs a health-gated Compose rollout over verified SSH, and reloads Caddy without restarting other portfolio projects. See the [shared demo host runbook](docs/shared-demo-host.md) for provisioning, DNS, GitHub variables, security boundaries, capacity planning and onboarding Java or TypeScript repositories.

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
- Same-origin cloud delivery
  - CloudFront serves Angular and proxies API routes, avoiding production CORS ambiguity.
- Transactional event publication
  - workflow events are persisted with domain changes, leased with `FOR UPDATE SKIP LOCKED`, retried with backoff, and sent to SQS or Service Bus.
- Cost-aware AWS networking
  - demo Fargate tasks run in public application subnets without NAT gateways while PostgreSQL and Redis remain isolated and security-group restricted.
- Explicit production/demo separation
  - managed AWS services remain the production reference while a single-node Lightsail profile keeps the live portfolio affordable without pretending to provide production high availability.

## Remaining Limitations

- File uploads are modeled as evidence metadata and URIs rather than full object storage integration.
- A custom domain, ACM certificate, WAF policy and Route 53 record are intentionally account-specific and not created by the portable CDK stack.
- Reminder scheduling is product-demo oriented; the outbox publisher is production-style but there is no separate long-running scheduler service.
- Frontend component tests are light compared to backend workflow coverage.
- The AWS environment must be bootstrapped once with an authenticated account before GitHub OIDC can deploy it.
- The shared demo host is a single failure domain and is intended only for public portfolio data; local logical backups are not a substitute for off-host production backups.

## Future Improvements

- SSO / SAML / SCIM support for enterprise identity integration
- Signed object storage uploads for documents and evidence
- Saved filters, team-specific views, and user preference persistence
- Advanced dependency graph visualization and critical path simulation
- Expanded browser test coverage for end-to-end business workflows
- OpenTelemetry tracing, WAF managed rules, and CloudWatch alarm/SNS escalation policies

## Repository Structure

```text
.
├── backend
│   ├── src/Obligra.Api
│   └── tests/Obligra.Api.Tests
├── frontend
│   └── apps
│       ├── angular
│       └── web
├── infrastructure
│   └── aws
│       ├── bin/obligra.ts
│       └── bin/shared-demo.ts
├── deploy
│   ├── helm/obligra
│   ├── shared-demo
│   └── shared-host
├── diagrams
│   ├── architecture.mmd
│   └── erd.mmd
├── docs
│   ├── previews
│   └── screenshots
├── docker-compose.yml
└── .github/workflows
    ├── ci.yml
    ├── deploy-aws.yml
    ├── deploy-shared-demo.yml
    └── provision-shared-demo-host.yml
```
