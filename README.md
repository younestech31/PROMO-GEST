# PROMO GEST

Local-first, self-hosted, multi-user ERP for Algerian real-estate development organizations (*promoteurs immobiliers*). The target product is a modular ERP with organization-wide modules and a contextual project workspace; the current phased implementation status is tracked in `docs/MASTER-ROADMAP.md`, with Phase 1 closure gates in `docs/PHASE-1-CLOSURE-GATES.ar.md`.

## Product and architecture

- **Deployment:** one local application server and one PostgreSQL 18 database per organization.
- **Data boundary:** company, employee, customer, project, financial, contractual and document data remain on the organization's own server. Cloud services are not production data stores.
- **Application:** ASP.NET Core 10 Web API + React 19 SPA, served same-origin by the local API.
- **Database:** PostgreSQL 18, with separate provisioning, migration-owner and restricted runtime identities.
- **Localization:** Arabic (RTL) and French (LTR), DZD, Algerian geography and administrative reference data.
- **Architecture:** modular monolith with explicit business-module boundaries; no premature microservices.

Read these documents before making architectural or data-model changes:

1. [System architecture](docs/SYSTEM-ARCHITECTURE.md)
2. [Enterprise module boundaries and master-data ownership](docs/ERP-MODULE-ARCHITECTURE.md)
3. [Project navigation and active-context UX](docs/PROJECT-NAVIGATION-UX.md)
4. [Security model](docs/SECURITY.md)
5. [Database design and trust boundaries](docs/DATABASE-DESIGN.md)
6. [Product milestones and delivery gates](docs/MASTER-ROADMAP.md)
7. [Current repository foundation audit](docs/FOUNDATION-AUDIT-2026-11.md)
8. [Organization-wide Party and master-data design](docs/PARTY-MASTER-DATA.md)
9. [Algerian administrative reference-data governance](docs/REFERENCE-DATA-GOVERNANCE.md)
10. [Algerian real-estate legal domain baseline](docs/ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md)
11. [Independent engineering audit — 20 November 2026](docs/AUDIT-2026-11-20.ar.md) (Arabic; lifecycle, operations, supply-chain and frontend findings with a P0/P1/P2 plan) and its [second-pass delta review](docs/AUDIT-2026-11-20-R2.ar.md)

## Technology stack

- **Frontend:** React 19, TypeScript strict mode, Vite, Tailwind CSS v4, locally bundled fonts.
- **Backend:** ASP.NET Core Web API / .NET 10 LTS, C#.
- **Persistence:** EF Core 10 and Npgsql.
- **Database:** PostgreSQL 18, single-tenant per organization.
- **Local document storage:** filesystem storage with database metadata and integrity checks.
- **Tests:** Node.js test runner, xUnit, and PostgreSQL 18 integration tests.

## Repository layout

- `apps/local-web/` — React + TypeScript frontend and Vite preview middleware.
- `src/PromoGest.Api/` — ASP.NET Core API and static SPA host.
- `src/PromoGest.Application/` — application use cases, authorization orchestration and repository ports.
- `src/PromoGest.Domain/` — business entities, invariants, enums and domain exceptions.
- `src/PromoGest.Contracts/` — typed HTTP request and response contracts.
- `src/PromoGest.Infrastructure/` — EF Core, PostgreSQL migrations, repositories, security and local file storage.
- `tests/` — domain, application and PostgreSQL integration tests.
- `deploy/` — Windows/Linux service, reverse proxy and PostgreSQL provisioning configuration.
- `scripts/` — production builds and backup/restore/verification scripts.
- `docs/` — architecture decisions, operating procedures, module specifications, audits and delivery roadmap.

## Canonical development and verification commands

**Use the repository root** for all Node.js commands. The authoritative npm lockfile is the root `package-lock.json`; do not run a separate `npm install` from `apps/local-web`.

### Frontend

```bash
npm ci --no-audit --no-fund
npm run lint
npm run check:test-scope
npm run check:npm-scripts
npm test
npm run build
npm run build:aspnetcore
```

The root scripts run the TypeScript strict check, the two repository guards, the `node:test` suite, and the Vite production build into `apps/local-web/dist` (or `src/PromoGest.Api/wwwroot` for the ASP.NET Core host). `apps/local-web` deliberately has **no** `package.json`, lockfile or `vite.config.ts`; the root `package.json`, root `package-lock.json` and root `vite.config.ts` are the only frontend toolchain, and `npm --prefix apps/local-web …` is not a supported command.

### Backend — .NET 10

```bash
dotnet build src/PromoGest.sln --configuration Release
dotnet test tests/PromoGest.Domain.Tests/PromoGest.Domain.Tests.csproj --configuration Release
dotnet test tests/PromoGest.Application.Tests/PromoGest.Application.Tests.csproj --configuration Release
```

### PostgreSQL 18 integration tests

Use an isolated disposable test database. The integration suite provisions databases through the dedicated test provisioner, applies migrations as the migration owner, and exercises HTTP/database operations as the restricted runtime identity.

```bash
dotnet test tests/PromoGest.IntegrationTests/PromoGest.IntegrationTests.csproj --configuration Release
```

Configure `PROMOGEST_TEST_DB_CONNECTION` only for an isolated PostgreSQL 18 test instance. Never point test automation at an organization database or the existing Google AI Studio preview data.

### Production artifact build (build machine only)

- Windows: `./scripts/build-production.ps1`
- Linux: `./scripts/build-production.sh`

These scripts compile the frontend, copy the verified static output into `src/PromoGest.Api/wwwroot`, run the relevant .NET checks, and publish a self-contained API executable. This is a build operation, not authorization to install or deploy the artifact.

## Development preview versus database-backed testing

The disposable **in-memory development API** requires an explicit opt-in:

```bash
PROMOGEST_VITE_ONLY=1 npm run dev
```

Do not combine that flag with `ASPNETCORE_URL` or Cloud SQL settings. Its data is ephemeral and it does not prove PostgreSQL persistence, production authentication, database authorization or migrations. Without either an API target or the explicit demo flag, the launcher exits with an error.

For a local database-backed development session, export the backend connection and settings in the launching environment and set `ASPNETCORE_URL`, for example `ASPNETCORE_URL=http://127.0.0.1:5055 npm run dev`. Vite reads its own settings from the root `.env`, but the launcher does **not** automatically export backend settings from that file to ASP.NET Core. Alternatively, use the documented Cloud SQL development connection script and inspect its logs and health response. Cloud SQL is optional development infrastructure only; it is not the local-first production architecture. Do not run migrations against an existing preview database unless a separate backup and explicit operational approval are in place.

## Isolated Production HTTPS staging rehearsal

The Linux CI job also runs a separate four-profile Arabic/French desktop/mobile rehearsal
of the published application in **Production** mode behind Caddy HTTPS, using fresh
PostgreSQL 18 databases and encrypted persistent Data Protection keys. It checks first-run
setup, secure cookies, CSRF, organization/document persistence across an API restart,
P1-05 financial visibility/write boundaries, and logout/replay denial. It additionally
checks non-admin organization profile access, explicit `org.manage` authorization,
audit, and permission revocation in an existing session; see the
[P1-09 Production verification record and permanent screenshots](docs/P1-09-PRODUCTION-ACCEPTANCE.md). The
[P1-19 session-security verification record](docs/P1-19-PRODUCTION-ACCEPTANCE.md) covers
pre-restart sessions, bilingual privacy notices, selective revocation, explicit
current-device confirmation and independent cookie replay denial, with reviewed screenshots. See also
the [P1-17 language preference record](docs/P1-17-PRODUCTION-ACCEPTANCE.md) for real
save/reload/fresh-login/restart persistence, injected network failure, stale-stamp
recovery, audit and reviewed screenshots. The [P1-15 team acceptance record](docs/P1-15-PRODUCTION-ACCEPTANCE.md)
adds Production HTTPS sole-manager protection, replacement handover, exact audit
checks and actual reviewed screenshots, including the restored mobile Manage Access action.

See the [Arabic execution report and screenshots](docs/STAGING-ACCEPTANCE-2026-11-27.ar.md)
for actual run outcomes, tested source revisions and limitations. The scripts refuse
arbitrary targets; they are not deployment commands. This isolated rehearsal does not
replace organization-local installation, certificate-trust distribution or operator/legal acceptance.

## Delivery rules

- Work on isolated feature branches and reviewed pull requests; do not push directly to `main`.
- Do not deploy hosted builds or install a production artifact without explicit approval.
- Do not alter existing Cloud SQL or organization data as part of source-code testing.
- Every business module needs explicit data ownership, server-side authorization, lifecycle rules, audit coverage, regression tests, and an operational acceptance scenario.
