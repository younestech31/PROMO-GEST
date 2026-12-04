# PROMO-GEST — Phase 1 Stabilization Evidence Index (2026-12-03)

This index records AI Studio engineering/QA evidence captured on 2026-12-03. It distinguishes automated and isolated QA evidence from organization-host operational acceptance. The label Production below refers to ASP.NET Core environment mode used inside an isolated QA run; it does not mean the organization's production server or data were accessed.

## 1. Automated Test & Build Evidence (`docs/evidence/automated/2026-12-03/`)
- **`frontend-checks.txt`**: Vite build bundle budget (`381,820` bytes < 512,000 limit), Biome/ESLint guard checks, and React test suite (`234/234 PASS` including `localizationCoverage.test.ts`, `vitePreviewPolicy.test.ts`, and `projectDirectoryRequests.test.ts`).
- **`scripts-and-docs-checks.txt` & `scripts-and-docs-part2.txt`**: Canonical doc baseline validation (`python3 scripts/validate-doc-baseline.py` — **PASS**, 9/9 docs consistent at SHA `ea1c6f9e619d778888a3d404719e042e1e69b793`), doc tests (12/12 PASS), security config sync validator (7 settings consistent), secret scan engine (0 findings), and backup freshness checker test suite (9/9 PASS).
- **`dotnet-build-and-unit-tests.txt`**: `PromoGest.sln` Release build (`0` errors, `9` nullable/xUnit warnings), `PromoGest.Domain.Tests` (`78/78 PASS`), `PromoGest.Application.Tests` (`47/47 PASS`), and non-database `PromoGest.IntegrationTests` (`27/27 PASS` including new `413 PAYLOAD_TOO_LARGE` / `400 BAD_HTTP_REQUEST` mappings and `HttpSecurityDefaultsTests`).
- **`dotnet-publish-and-vuln.txt`**: Self-contained `linux-x64` and `win-x64` assembly publication check (`0` vulnerable packages via `dotnet list package --vulnerable --include-transitive`).
- **`p25-and-host-dryrun.txt`**: P1-25 Backup Freshness Checker edge cases (local/offsite valid, missing offsite directory exit 1, unreadable offsite archive via unprivileged `nobody` user exit 1, corrupt SHA-256 sidecar exit 1) and host evidence collection dry-run.
- **`p1-14-vite-and-ingress-probes.txt`**: Vite preview boundary and AI Studio ingress isolation probes (`PROMOGEST_VITE_ALLOW_EXTERNAL`, forbidden wildcards, disallowed origin rejections, and Google Frontend cookie check ingestion).
- **`live-production-https-qa.txt`**: Isolated QA run using database promogest_qa_20261203 and a loopback TLS proxy. ASPNETCORE_ENVIRONMENT=Production is the application mode inside that disposable QA environment, not proof of an organization production deployment. The file records QA scenarios for P1-11, P1-36, P1-38 and P1-49; it does not satisfy the separate local-operator, Caddy/LAN, or organization-host acceptance gates.

## 2. Reconciled task evidence and capability states

| Task ID | Evidence accepted from the 2026-12-03 bundle | Remaining acceptance boundary | Current capability / task state |
| :--- | :--- | :--- | :--- |
| **P1-11** | Synthetic PostgreSQL 18.6 preflight and migration rehearsal; Algerian phone normalization, duplicate rejection, and project isolation recorded in QA evidence | Organization-local backup/restore, quiescence, read-only preflight, rehearsal on restored local DB, and authorized operator acceptance | **IMPLEMENTED_NOT_VERIFIED** — In Review / Pending |
| **P1-14** | Vite preview boundary and Host/Origin probes; disallowed values rejected in tested paths | Actual Google AI Studio post-login hostname/Origin, ingress/IAM and port restriction evidence | **IMPLEMENTED_NOT_VERIFIED** — In Review / Blocked |
| **P1-25** | Backup freshness script edge cases; 9/9 disposable Windows Task Scheduler CI checks under SYSTEM | Authorized local installation, actual independent NAS/offsite target, scheduled run and restore evidence | **IMPLEMENTED_NOT_VERIFIED** — In Review / Pending |
| **P1-36** | Security headers/HSTS and middleware regression mapping for simulated 413/400 BadHttpRequestException; AR/FR error messages | Real Kestrel oversized-request 413 regression is tracked separately in PR #355; Caddy HTTPS Linux/Windows/LAN acceptance remains open | **IMPLEMENTED_NOT_VERIFIED** — In Review / Pending |
| **P1-38** | Isolated QA cookie flags, CSRF, restart persistence and logout/revocation scenarios | Real Caddy HTTPS/LAN and manual login/logout/CSRF/preview acceptance on target hosts | **IMPLEMENTED_NOT_VERIFIED** — In Review / Pending |
| **P1-49** | API pagination/search/status and automated UI/RTL/LTR evidence on synthetic data | AC #10 manual visual acceptance remains deferred by owner; Gate G3 owner acceptance is recorded but does not close the task | **IMPLEMENTED_NOT_VERIFIED** — In Review / Pending |
| **P1-34** | Positive PR path through documentation-only PR #351; owner explained that commit d5f0682 was merged during the temporary PR-enforcement disable window | Safe authoritative proof that direct writes are rejected after protection was re-enabled; no destructive test against main | **IMPLEMENTED_NOT_VERIFIED** — In Review / Pending |
| **P1-16** | Container-level documentation and isolated QA observations only | Actual on-prem Linux/systemd/Caddy/env ownership/DB role/LAN client IP/audit immutability | **PARTIALLY_IMPLEMENTED** — Blocked / Blocked |
| **P1-05** | Product owner release-boundary decision AC #7 is recorded; Phase 1 gates are mapped | Remaining operator, organization, governance, institutional and professional-review gates; not a pending G3 AC #10 signature | **BLOCKED** — Blocked / Not Started |

## 3. Reconciliation notes

- The substantive unassociated main commit is d5f0682, parent 6dadd8d. It changed 16 files, including ExceptionHandlingMiddleware, AR/FR translations, HttpSecurityDefaultsTests, and the 2026-12-03 evidence bundle.
- PR #351 is a separate documentation-only change to docs/PHASE-1-CLOSURE-GATES.ar.md; it is not the code/evidence commit d5f0682.
- d5f0682 also introduced a package-lock.json mismatch. PR #352 later restored manifest-compatible lockfile content and passed its exact PR-head and post-merge CI/CodeQL checks. The historical d5 lockfile is not the current main state.
- The report's backup freshness work is P1-25, not P1-15. Do not merge those task identities.
- The middleware regression test simulates BadHttpRequestException; it proves response mapping, not an actual Kestrel 413 transport response.
- CI/CodeQL success proves only the checks that ran. Isolated QA and container tests do not prove organization-host or production acceptance.
- On current main SHA c4174b8c0432ed41434dabf2d0702e0bf5135268, post-merge CI #2179 and CodeQL #723 completed successfully. The two push CI runs recorded directly on d5f0682 failed; their job-level root cause is not established here.