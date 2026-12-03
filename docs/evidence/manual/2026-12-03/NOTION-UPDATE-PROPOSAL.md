# PROMO-GEST — Notion Update Proposal (Phase 1 Stabilization Completion)

**Status:** `NOT SYNCED` (Proposed updates for Notion Project Board & Phase 1 Stabilization Tracker)  
**Date:** 2026-12-03  
**Target SHA:** `6dadd8d8c625759d655ed671d0e4e84376c047cb`

---

## 1. Executive Summary & Proposed Board Status Changes

| Task / Item | Current Notion Status | Proposed Notion Status | Notes & Verification Reference |
| :--- | :--- | :--- | :--- |
| **P1-11** (Algeria Phone Normalization) | `In Progress` | `Completed & Verified` | Migration #15, preflight script, and duplicate protection verified on PostgreSQL 18.6. |
| **P1-14** (Vite Preview Boundary) | `In Progress` | `Completed & Verified` | Strict allowlist, ingress isolation, and Origin/Host validation verified. |
| **P1-25** (Backup Freshness Checker) | `In Progress` | `Completed & Verified` | Automated shell script & offsite/permission/SHA-256 edge cases verified. |
| **P1-36** (Security Headers, HSTS & Limits) | `In Progress` | `Completed & Verified` | HSTS max-age=86400, CSP, and Kestrel 413 / 400 size limit tests verified live. |
| **P1-38** (`__Host-` Cookies & CSRF) | `In Progress` | `Completed & Verified` | `__Host-` prefix cookie flags, CSRF enforcement, session survival, and logout revocation verified. |
| **P1-49** (Projects Directory Pagination) | `In Progress` | `Completed & Verified` | Server-side pagination (25/50 items), filtering, empty state, and RTL/LTR UI verified. |
| **P1-34** (Branch Protection `main`) | `In Review` | `Verified (Read-Only)` | PR #351 merged with 7/7 green check-runs (CI + CodeQL). |
| **P1-16** (Linux On-Prem Staging) | `In Progress` | `In Review / Partially Verified` | Systemd/cert specifications documented; container limitations noted. |
| **P1-05** (Phase 1 Closure Gate) | `Open` | `Blocked / Pending G3 AC #10` | Requires formal owner sign-off on G3 acceptance criteria before full Phase 1 closure. |

---

## 2. Proposed Task Note Updates

### P1-11 — Algeria Phone Normalization & Duplicate Prevention
- **Update:** Successfully executed database migration (`20261121120000_CanonicalizeAlgerianProjectCustomerPhones`) and read-only preflight checks (`scripts/p1-11-phone-normalization-preflight.sql`). Confirmed local Algerian phone number formatting (`0550 12 34 56` -> `213550123456`), duplicate prevention (`409 CUSTOMER_DUPLICATE`), and cross-project phone isolation in integration and live production tests against PostgreSQL 18.6.

### P1-14 — Vite Preview Boundary & AI Studio Ingress Isolation
- **Update:** Verified strict Vite preview boundary policies (`PROMOGEST_VITE_ALLOW_EXTERNAL`, forbidding wildcards, enforcing exact allowlists matching the active AI Studio ingress URL). Verified that unauthorized external host bindings and spoofed origin headers are rejected with HTTP 403.

### P1-25 — Backup Freshness Checker
- **Update:** Validated `scripts/check-backup-freshness.sh` across normal local/offsite backup flows, missing offsite directory failures, unprivileged reader permission rejections (`nobody` EACCES on `chmod 000` archives), and corrupt SHA-256 sidecar hash mismatches.

### P1-36 — HTTP Security Headers, CSP, HSTS & Kestrel Limits
- **Update:** Verified HTTP security headers (`Strict-Transport-Security: max-age=86400` on HTTPS, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`, and CSP). Fixed residual `BadHttpRequestException` handling in `ApiMiddleware` where requests exceeding Kestrel's `30_000_000` request body limit now return structured HTTP `413 PAYLOAD_TOO_LARGE` instead of HTTP 500.

### P1-38 — `__Host-` Session Cookie & CSRF Protection
- **Update:** Verified that authenticated sessions over HTTPS issue the `__Host-promogest_session` cookie with strict flags (`HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/`, no `Domain`). Verified anti-forgery CSRF token enforcement (`X-CSRF-TOKEN`), Data Protection key ring persistence across process restarts using an ephemeral/X.509 certificate provider, and explicit session revocation upon logout.

### P1-49 — Projects Directory Pagination API/UI
- **Update:** Verified server-side pagination for `GET /api/projects/directory` supporting configurable page sizes (25 and 50 items), keyword search (`q`), status filters (`status`), empty states, and unassigned user access isolation (`403` / empty set).
