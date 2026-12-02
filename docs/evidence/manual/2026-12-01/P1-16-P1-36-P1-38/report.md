# P1-16 / P1-36 / P1-38 — Isolated Production HTTPS & Runtime Hardening Verification Report

> **Scope & Authority Notice:** Executed inside Google AI Studio against a published `Release` build of `PromoGest.Api` (`ASPNETCORE_ENVIRONMENT=Production`, serving the built `apps/local-web/dist/` SPA on `http://127.0.0.1:5181`) fronted by loopback `nginx` TLS (`https://127.0.0.1:8443`, self-signed SAN cert for `127.0.0.1`, `localhost`, and `promogest.lan`) and a disposable Cloud SQL PostgreSQL 18 database (`promogest_tls_qa_20261202`, dropped after completion). **This is supporting container verification ONLY — NOT on-prem Linux/Windows LAN deployment, Caddy host verification, backup/offsite restore drill (`P1-25`), or human operator sign-off.**

## Summary

| Check Area | Status | Observed Result (`p1-38-results.json` / `collect-phase1-host-evidence.json`) |
|---|---|---|
| Production SPA & Security Headers | `PASS` | `GET /` -> `200` SPA HTML; `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, CSP `frame-ancestors 'none'`; `/health/ready` & API `Cache-Control: no-store` |
| HSTS Policy & Loopback Exclusion | `PASS` (with Host note) | `Strict-Transport-Security: max-age=86400` emitted when `Host: promogest.lan` matches `deploy/linux/Caddyfile`; omitted (`null`) on loopback `127.0.0.1` per ASP.NET Core `HstsOptions.ExcludedHosts` (explaining `collect-phase1-host-evidence.py` `hsts_positive_max_age: FAIL` on `127.0.0.1`) and omitted on direct HTTP `:5181` |
| Preview Endpoint Disabled in Production | `PASS` | `GET /api/auth/preview-session` -> `404 ENDPOINT_NOT_FOUND` |
| Setup Bootstrap Token & Single-Init Guard | `PASS` | Missing `X-PROMOGEST-SETUP-TOKEN` -> `403 SETUP_BOOTSTRAP_FORBIDDEN`; valid init -> `201`; duplicate init -> `409 SETUP_ALREADY_INITIALIZED` |
| Secure Cookies, CSRF & Foreign Origin | `PASS` | Login sets `__Host-promogest_session` (`path=/; secure; samesite=strict; httponly`), expires legacy `promogest_session`, sets `promogest_csrf` (`secure; samesite=strict`); legacy cookie rejected `401`; missing/invalid CSRF rejected `403 CSRF_TOKEN_INVALID`; foreign `Origin` receives no `Access-Control-Allow-Origin` |
| Upload & Request Size Limits | `PASS` (with Kestrel status note) | Small PDF upload -> `201`; `27 MiB` multipart upload rejected `400` at `[RequestSizeLimit(26 * 1024 * 1024)]` (`27,262,976` bytes) once `nginx` temp-dir permissions were fixed (`nginxErrorBufferingNoticeCount: 2`, no `nginx` 500 masking); `>30 MB` JSON payload hit Kestrel `MaxRequestBodySize` (`30000000` bytes: `BadHttpRequestException: Request body too large`, logged cleanly and returned `500` via `ExceptionHandlingMiddleware` fallback) |
| First-Login Password Change & Session Revocation | `PASS` | Created employee & admin reset password (`201`/`204`) -> temp login sets `mustChangePasswordAtNextLogin: true` -> `/api/projects` blocked `403 PASSWORD_CHANGE_REQUIRED` -> `/api/auth/change-password` (`204`) -> relogin & `/api/projects` (`200`) -> `POST /api/auth/sessions/{id}/revoke` (`204`) -> `/api/auth/me` (`401`) |
| `audit_logs` Runtime Role Immutability | `PASS` | Runtime DB role `SELECT COUNT(*)` succeeded (`audit_count: 11`); `UPDATE audit_logs SET event_type = 'TAMPERED'` and `DELETE FROM audit_logs` both failed with PostgreSQL `42501: audit_logs is strictly append-only and cannot be updated or deleted` |
| Persistence Across Production API Restart | `PASS` | Restarting `PromoGest.Api` preserving `dpkeys/`, PKCS#12 Data Protection cert, and `storage/` kept `/health/ready` (`200`, `isInitialized: true`), existing `__Host-promogest_session` (`/api/auth/me` `200`, `prodadmin`), and uploaded document download (`200`, SHA-256 matched) |
| Linux Host / Operator / Caddy / Offsite Checks (`collect-phase1-host-evidence.py`) | `NOT_RUN / FAIL` (expected in container) | `systemd` units (`NOT_RUN`), `/etc/promogest/promogest.env` mode `0640` (`FAIL`), `/mnt/promogest-offsite` distinct mount (`FAIL`), backup freshness (`NOT_RUN`), `phase1Acceptance: NOT_GRANTED` |

## Key Notes & Residuals

1. **Non-blocking Kestrel 30 MB JSON mapping note:** On `multipart/form-data` > 26 MiB, ASP.NET Core MVC model binding returns `400` ProblemDetails (`27262976` bytes limit). On raw JSON > 30 MB (`MaxRequestBodySize = 30000000`), Kestrel throws `BadHttpRequestException: Request body too large`, which `ExceptionHandlingMiddleware` currently catches in its generic `catch (Exception)` block and maps to HTTP `500` instead of `413`. Size enforcement still blocks the payload cleanly; mapping `BadHttpRequestException` status codes explicitly could be considered separately if desired.
2. **Evidence & Scope Boundaries:**
   - Verified artifacts: `docs/evidence/manual/2026-12-01/P1-16-P1-36-P1-38/p1-38-results.json`, `docs/evidence/manual/2026-12-01/P1-16-P1-36-P1-38/collect-phase1-host-evidence.json`, and `docs/evidence/manual/2026-12-01/P1-16-P1-36-P1-38/p1-38-prod-loopback-https.png`.
   - **Capability State Assessment:** `IMPLEMENTED_NOT_VERIFIED` at the on-prem deployment level (`P1-16`, `P1-36`, `P1-38` application/TLS/runtime controls verified `PASS` in isolated container HTTPS; real on-prem Linux/Windows LAN host, Caddy TLS, `/etc/promogest/promogest.env` ACLs, and `P1-25` backup/restore drills remain pending operator execution).

## Cleanup
- Disposable database `promogest_tls_qa_20261202` was dropped and temporary `/tmp/p1_tls_clean` certificates, staging binaries, and logs were removed after completion.
