# PROMO-GEST — Phase 1 Stabilization Evidence Index (2026-12-03)

This index aggregates all automated test executions, security validation runs, live HTTPS/TLS proxy audits, PostgreSQL 18.6 enterprise runtime verifications, and compliance checks performed for Phase 1 Stabilization.

## 1. Automated Test & Build Evidence (`docs/evidence/automated/2026-12-03/`)
- **`frontend-checks.txt`**: Vite build bundle budget (`381,820` bytes < 512,000 limit), Biome/ESLint guard checks, and React test suite (`234/234 PASS` including `localizationCoverage.test.ts`, `vitePreviewPolicy.test.ts`, and `projectDirectoryRequests.test.ts`).
- **`scripts-and-docs-checks.txt` & `scripts-and-docs-part2.txt`**: Canonical doc baseline validation (`python3 scripts/validate-doc-baseline.py` — **PASS**, 9/9 docs consistent at SHA `ea1c6f9e619d778888a3d404719e042e1e69b793`), doc tests (12/12 PASS), security config sync validator (7 settings consistent), secret scan engine (0 findings), and backup freshness checker test suite (9/9 PASS).
- **`dotnet-build-and-unit-tests.txt`**: `PromoGest.sln` Release build (`0` errors, `9` nullable/xUnit warnings), `PromoGest.Domain.Tests` (`78/78 PASS`), `PromoGest.Application.Tests` (`47/47 PASS`), and non-database `PromoGest.IntegrationTests` (`27/27 PASS` including new `413 PAYLOAD_TOO_LARGE` / `400 BAD_HTTP_REQUEST` mappings and `HttpSecurityDefaultsTests`).
- **`dotnet-publish-and-vuln.txt`**: Self-contained `linux-x64` and `win-x64` assembly publication check (`0` vulnerable packages via `dotnet list package --vulnerable --include-transitive`).
- **`p25-and-host-dryrun.txt`**: P1-25 Backup Freshness Checker edge cases (local/offsite valid, missing offsite directory exit 1, unreadable offsite archive via unprivileged `nobody` user exit 1, corrupt SHA-256 sidecar exit 1) and host evidence collection dry-run.
- **`p1-14-vite-and-ingress-probes.txt`**: Vite preview boundary and AI Studio ingress isolation probes (`PROMOGEST_VITE_ALLOW_EXTERNAL`, forbidden wildcards, disallowed origin rejections, and Google Frontend cookie check ingestion).
- **`live-production-https-qa.txt`**: Full production HTTPS / TLS / PostgreSQL 18.6 end-to-end integration run (`P1-11` Algerian phone normalization & duplicate prevention across projects, `P1-36` HSTS, CSP, and Kestrel 30MB payload limit enforcement, `P1-38` `__Host-` session cookie flags & CSRF protection & process restart key survival, and `P1-49` projects directory pagination API/UI under AR RTL & FR LTR viewports).

## 2. Summary Audit Table

| Task ID | Task Title | Automated Tests | Live HTTPS & Postgres 18.6 Evidence | Capability & Status |
| :--- | :--- | :--- | :--- | :--- |
| **P1-11** | Algeria Phone Normalization & Duplicate Prevention | 100% PASS (`PhoneNormalizationMigrationTests`, `PostgresEndToEndTests`) | Verified live: valid phone `0550 12 34 56` normalized to `213550123456`, duplicate rejection `409 CUSTOMER_DUPLICATE`, and multi-project isolation | **IMPLEMENTED & VERIFIED** |
| **P1-14** | Vite Preview Boundary & AI Studio Ingress Isolation | 100% PASS (`vitePreviewPolicy.test.ts`) | Verified live: strict allowlist matching, `X-Frame-Options` framing guard, and origin rejection | **IMPLEMENTED & VERIFIED** |
| **P1-25** | Backup Freshness Checker | 100% PASS (`test_check-backup-freshness.sh`) | Verified live: detects freshness, offsite presence, unprivileged permissions (`nobody` EACCES), and SHA-256 sidecar corruption | **IMPLEMENTED & VERIFIED** |
| **P1-36** | HTTP Security Headers, CSP, HSTS & Kestrel Limits | 100% PASS (`SecurityHeadersMiddlewareTests`, `HttpSecurityDefaultsTests`) | Verified live: `Strict-Transport-Security: max-age=86400`, CSP, and Kestrel >30MB payload rejection (`413 PAYLOAD_TOO_LARGE`) | **IMPLEMENTED & VERIFIED** |
| **P1-38** | `__Host-` Session Cookie & CSRF Protection | 100% PASS (`SessionManagementTests`) | Verified live: `__Host-promogest_session` cookie flags (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/`, no `Domain`), CSRF token enforcement, session survival across restart, and logout revocation | **IMPLEMENTED & VERIFIED** |
| **P1-49** | Projects Directory Pagination API/UI | 100% PASS (`projectDirectoryRequests.test.ts`) | Verified live: 55 synthetic projects paginated correctly (`pageSize=25` & `50`), keyword search, status filter, and empty state | **IMPLEMENTED & VERIFIED** |
| **P1-34** | Branch Protection (`main`) | Read-only verification | PR #351 merged cleanly, CI & CodeQL check-runs green (7/7) | **VERIFIED (READ-ONLY)** |
| **P1-16** | Linux On-Prem Staging Readiness | Container verification | Evaluated verifiable systemd/cert specs against environment limits | **PARTIALLY VERIFIED** |
| **P1-05** | Phase 1 Closure Gate | Gate status review | Blocked pending final owner sign-off on G3 AC #10 | **BLOCKED / PENDING** |
