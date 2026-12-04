# P1-05 — Phase 1 Closure Verification Record (2026-12-04)

**Branch:** `arena/1cae0e3e-promo-gest` (base `89addf3b6f8a64429721ce43b9104a86a7b17d6f` of `main`)
**Scope:** Verify the in-repository engineering state of the remaining Phase 1 tasks, run every
automated check that is executable in this environment, and record exactly what still blocks
closure of each task and of the P1-05 gate.
**Result:** All in-repo engineering deliverables verified present, consistent, and passing the
runnable automated suites. **No task status was changed to Done** in this round: each of the six
open tasks has a remaining operational-acceptance item that requires a host, platform, database
operator, or practitioner, and none of that evidence exists in this environment. Closing on CI
green alone would fabricate acceptance evidence.

## 1. What was verified this round

### 1.1 Repository engineering state (code audit)

| Task | Deliverables verified present in repo |
| --- | --- |
| P1-25 backup freshness | `scripts/check-backup-freshness.sh`, `scripts/check-backup-freshness.ps1`, `scripts/register-backup-freshness-task.ps1`, `scripts/backup-promogest.sh`, `deploy/linux/promogest-backup{,-verify}.{service,timer}`, Windows installer staging |
| P1-11 phone normalization | Migration `20261121120000_CanonicalizeAlgerianProjectCustomerPhones` (Up canonicalizes `0xxxxxxxxx` → `213xxxxxxxxx`, refuses on invalid length or collision groups; Down restores legacy form), `scripts/p1-11-phone-normalization-preflight.sql` (read-only, UUID-only output), `docs/P1-11-PHONE-NORMALIZATION-OPERATOR-RUNBOOK.md`, `normalized_phone` check constraint `^[0-9]{7,15}$` |
| P1-14 Vite isolation | `apps/local-web/vitePreviewPolicy.ts` + `dev-api-middleware.ts` + root/app Vite configs, `DevelopmentPreviewCookiePolicy.cs`, preview-session route guarded to Vite-only middleware, `preview-session` and demo-admin excluded from production build |
| P1-16 Linux acceptance artifacts | `deploy/linux/promogest.service` (Production env, `ASPNETCORE_URLS=http://127.0.0.1:5080`, `EnvironmentFile=/etc/promogest/promogest.env`, hardened systemd flags), `Caddyfile` (LAN reverse proxy to `127.0.0.1:5080`), `promogest.env.template`, `appsettings.Production.template.json` |
| P1-36 HTTP security | `HttpSecurityDefaults.cs` (Kestrel 30 MB body, 15 s headers, 2 min keep-alive), `SecurityHeadersMiddleware` (CSP `object-src 'none'`, nosniff, X-Frame-Options DENY, Referrer-Policy, Permissions-Policy, `no-store` on API/health), Production-only HSTS (1 day, no subdomains/preload) after `UseForwardedHeaders` |
| P1-38 session cookie | `SessionCookieDefaults` `__Host-promogest_session` prefix outside plain-HTTP Development, `Secure/HttpOnly/SameSite=Strict/Path=/`, CSRF middleware on state-changing `/api` calls, preview Partitioned handling in `DevelopmentPreviewCookiePolicy` |

### 1.2 Automated checks executed (all pass)

| Suite | Command | Result |
| --- | --- | --- |
| Frontend unit tests | `npm test` | **220/220 pass** (incl. `vitePreviewPolicy`, `devPreviewCookies`, `csrf`, `sessionsSecurityWorkflow`, `appRuntime`, `logoutSafety`) |
| TypeScript lint | `npm run lint` (`tsc --noEmit`) | clean |
| Biome ratchet | `npm run lint:js` + `lint:js:guard` | holds; warnings shrank 51 → 48 |
| Production build | `npm run build` | succeeds; bundle scan: no `demo.admin`, no `preview-session`, no demo login entry — `isPreviewMode` is compiled to `false` and gated by `import.meta.env.DEV` |
| Backup freshness (P1-25) | `bash scripts/test_check-backup-freshness.sh` | **16/16 pass** (stale/missing/tampered artifacts, sidecar, offsite copies, range validation, newest-artifact rule) |
| Repository hygiene | `python3 scripts/test_check_repository_hygiene.py` | 12/12 OK |
| Secret scan | `python3 scripts/test_scan_secrets.py` | 10/10 OK |
| Docs baseline | `python3 scripts/test_validate_doc_baseline.py` + `validate-doc-baseline.py --main-ref origin/main` | 12/12 OK; baseline consistent across 9 canonical documents at `2f9d79e` (PR #362, 2026-12-04) |
| Host evidence collector | `python3 scripts/test_collect_phase1_host_evidence.py` | 9/9 OK |
| Browser acceptance harness contract tests | `tests/browser/test_*.py` (10 suites) | all OK (session security, revocation, navigation, documents, budget, permissions, language, team, embedded, commercialization) |

### 1.3 Not executable in this environment (recorded, not substituted)

- .NET 10 builds and the C# test suites (`PhoneNormalizationMigrationTests`, `HttpSecurityDefaultsTests`, `SecurityHeadersMiddlewareTests`, `ProductionSecurityAndHardeningTests`, `SessionManagementTests`, `PostgresEndToEndTests`, …) — no .NET SDK in the sandbox and the installer host is outside the permitted egress list. CI evidence already recorded on each task page remains the authority for these.
- Live PostgreSQL 18 migration rehearsal (P1-11 Up/Down on a disposable database) — no PostgreSQL in the sandbox.
- Live Linux/Windows host acceptance, Google AI Studio platform evidence, real-browser LAN HTTPS acceptance — require the organization hosts/platform, by design.

## 2. Task status decisions this round

| Task | Status before | Verification State before | Decision |
| --- | --- | --- | --- |
| P1-25 | In Review | Pending | **Stays In Review.** Implementation + Linux/Windows test suites verified. AC #5 (Windows Task Scheduler install, 06:00 daily, SYSTEM, offsite, deliberate-failure `LastTaskResult`, real restore) needs a disposable Windows host with an administrator. |
| P1-11 | In Review | Pending | **Stays In Review.** Migration, constraints, preflight script and runbook verified. Remaining: fresh backup + restore proof, quiesced writes, authorized read-only preflight on the organization DB, human collision review, disposable Up/Down/restore rehearsal, then a separately approved real migration. |
| P1-14 | In Review | Blocked | **Stays Blocked.** Code boundary verified clean. Remaining: actual Google AI Studio hostname, post-login browser Origin, Cloud Run ingress settings, IAM invoker principals, platform port/interface restrictions — evidence only the platform owner can produce. |
| P1-16 | Blocked | Blocked | **Stays Blocked.** Deployment artifacts and Production guards verified. Remaining: live Linux staging with operator evidence (Production env, env-file connection, 0640 root config, loopback-only API, LAN audit IP, audit-log immutability, one-time setup with 409 on re-init). |
| P1-36 | In Review | Pending | **Stays In Review.** Headers/Kestrel/HSTS verified in code and CI. Remaining: live HTTPS verification behind Caddy on Linux and Windows (limits, HSTS, headers, CSRF/session/preview unaffected). |
| P1-38 | In Review | Pending | **Stays In Review.** `__Host-` cookie + CSRF behavior verified in code, CI and the frontend suites. Remaining: real browser sign-in/out over HTTPS/LAN, session survival across API restart, CSRF rejection, subdomain isolation, Preview `Partitioned` behavior, on both Linux and Windows. |
| P1-05 | Blocked | Not Started | **Stays Blocked.** Gate cannot pass while P1-11, P1-14, P1-16, P1-25, P1-36, P1-38 remain open, and G14 (Algerian legal/tax/accounting practitioner review) has no recorded review. |

Nothing was closed because the remaining items are evidence-producing acceptance sessions, not
code work. No task status, verification state, or acceptance criterion was weakened.

## 3. Phase 1 gate table (P1-05)

| Gate | Subject | Current state |
| --- | --- | --- |
| G1–G5, G10, G11, G13 | task closure, baseline/traceability, RTL/LTR, integration tests | satisfied by existing evidence and the re-verified docs baseline (9 canonical documents consistent at `2f9d79e`) |
| G6 | P1-11 | awaiting organization-local preflight + disposable rehearsal |
| G7 | P1-14 | awaiting platform evidence |
| G8 | P1-16 / P1-36 / P1-38 | awaiting Linux + Windows host acceptance |
| G9 | P1-25 | awaiting Windows install acceptance + offsite/restore proof |
| G12 | governance | recorded as governance-achieved (per task register) |
| G14 | legal/tax/accounting review | no Algerian practitioner review recorded — still required |
| G15 | release-scope ratification | first-release scope decision already recorded (Done/Verified tasks only; P1-02 permanently excluded) |

## 4. Recommended acceptance order (operational sessions)

1. **P1-14** — capture platform evidence (hostname, ingress, IAM invoker principals, port/interface
   restrictions, post-login Origin). No configuration changes needed; read-only proof.
2. **P1-11** — verify backup/restore, quiesce writes, run read-only preflight on the organization DB,
   review collisions manually, run Up/verify/Down/restore on a disposable PostgreSQL 18 database.
   Real migration only after separate explicit approval.
3. **P1-16** — one Linux staging session: Production environment, env-file DB connection, 0640 root
   config, API on `127.0.0.1:5080` only, Caddy LAN ingress, real client IP in audit,
   `promogest_app` cannot UPDATE/DELETE/TRUNCATE `audit_logs`, one-time setup then 409.
4. **P1-36 + P1-38** — reuse the same Linux staging for headers/HSTS/limits and `__Host-`
   sign-in/out, session restart survival, CSRF rejection; repeat on Windows.
5. **P1-25** — install the Windows monitor on a disposable installation, confirm 06:00 daily SYSTEM
   task, offsite delivery, success/failure `LastTaskResult`, and a real restore.
6. **P1-05** — match every gate to its evidence, record G14 practitioner review and G15 ratification,
   then close Phase 1.

Sessions 3–5 can be coordinated into shared host sessions to avoid duplication.

## 5. What was deliberately not redone

- No rebuild of P1-25, P1-36 or P1-38 implementations; automated tests already cover them.
- No re-testing of P1-49 (closed Done/Verified).
- P1-02 stays Deferred; it is not a gate.
- No Phase 2 work; Phase 1 gates remain open.
- No change to the organization database, production, IAM, or credentials to bypass missing evidence.
