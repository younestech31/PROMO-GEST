# P1-14 — Google AI Studio Preview Isolation Verification Report

> **Scope & Authority Notice:** This report documents supporting automated and runtime verification executed inside the Google AI Studio container (`main @ acd837b9a28e552cc511099a3e55e9a63985e48f`, `2026-12-01`). It distinguishes verified Vite/API/bundle isolation from platform-operator controls (Cloud Run ingress, Google Cloud IAM, authorized-user edge session behavior) that cannot be proven solely from inside the workspace container.

## Summary

| Check Area | Status | Evidence |
|---|---|---|
| Startup Fail-Closed Policy (`vitePreviewPolicy.ts` via Vite CLI) | `PASS` | `p1-14-results.json` (`startupGuards`) |
| Isolated Vite-Only Demo Preview (`PROMOGEST_VITE_ONLY=1`, `:4181` / `:4183`) | `PASS` | `p1-14-vite-preview-demo-button.png`, `p1-14-results.json` (`viteOnlyPreview`) |
| Real Development ASP.NET Core API Rejects Preview Session (`:5055`) | `PASS` | `GET /api/auth/preview-session` -> `404 ENDPOINT_NOT_FOUND` |
| External Host & Exact Origin Allowlist (`PROMOGEST_VITE_ALLOW_EXTERNAL=1`, `:4182`) | `PASS` | `p1-14-results.json` (`externalAllowlist`) |
| Production Frontend Bundle Audit (`npm run build` -> `apps/local-web/dist/`) | `PASS` | `p1-14-results.json` (`bundleAudit`, zero marker hits) |
| Unauthenticated Edge Gate on Live `ais-dev-*` / `ais-pre-*` URLs | `PASS` (edge gate active) / `INCONCLUSIVE` (post-Google-login session) | `p1-14-ais-dev-edge-gate.png`, `p1-14-results.json` (`liveUrls`) |
| Google Cloud IAM, Cloud Run Ingress, Port ACLs, Authenticated Edge Round-Trip | `BLOCKED` | Requires platform/Cloud Run operator credentials outside container |

**Capability State Assessment:** `PARTIALLY_IMPLEMENTED` / `IMPLEMENTED_NOT_VERIFIED` at platform level (application/Vite isolation controls verified `PASS`; platform IAM, Cloud Run ingress/ports, and interactive Google-authenticated browser verification on `ais-dev` remain `BLOCKED` for the authorized platform operator).

## Detailed Results

### 1. Fail-Closed Startup Guards (`startupGuards`)
Executed `vite` directly against `apps/local-web/vite.config.ts` with explicit env overrides (including overriding `.env` `ASPNETCORE_URL` and `SQL_*`):
- `vite_only_plus_sql_host` (`PROMOGEST_VITE_ONLY=1` + `SQL_HOST=/tmp/fake-pg`): exit code `1` (`failedClosed: true`), refused with `PROMOGEST_VITE_ONLY=1 cannot be combined with Cloud SQL settings`.
- `vite_only_plus_aspnetcore_url` (`PROMOGEST_VITE_ONLY=1` + `ASPNETCORE_URL=http://127.0.0.1:5055`): exit code `1` (`failedClosed: true`), refused with `PROMOGEST_VITE_ONLY=1 cannot be combined with ASPNETCORE_URL`.
- `external_host_without_opt_in` (`--host 0.0.0.0` without `PROMOGEST_VITE_ALLOW_EXTERNAL=1`): exit code `1` (`failedClosed: true`), refused with `External Vite binding "0.0.0.0" is blocked`.
- `external_wildcard_host_rejected` (`PROMOGEST_VITE_ALLOW_EXTERNAL=1` + `PROMOGEST_VITE_ALLOWED_HOSTS=*.example.test`): exit code `1` (`failedClosed: true`), refused with `wildcards are forbidden`.

### 2. Isolated Vite Demo Preview vs Real API (`viteOnlyPreview`)
- **Fresh Vite-only instance (`:4181`):** `GET /api/auth/preview-session` returned `200` with `X-PROMOGEST-PREVIEW-TOKEN` header and synthetic org `مؤسسة تجريبية لمعاينة PROMO GEST`. Playwright UI screenshot (`p1-14-vite-preview-demo-button.png`) verified the demo warning card and button `"الدخول إلى مساحة المعاينة"`.
- **After Real Setup Initialization (`:4183`):** After `GET /api/auth/csrf` + `POST /api/setup/initialize` (`201`), `GET /api/auth/preview-session` returned `409` (`code: "PREVIEW_DEMO_NOT_AVAILABLE"`). Note: during testing, `dev-api-middleware.ts` threw `TypeError` if `address` was omitted (`body.address.trim()`), confirming `address` is required by the dev-only stub.
- **Real Development ASP.NET Core API (`127.0.0.1:5055`):** `GET /api/auth/preview-session` returned `404` (`code: "ENDPOINT_NOT_FOUND"`).

### 3. External Host and Origin Allowlist (`externalAllowlist`)
With `PROMOGEST_VITE_ONLY=1`, `PROMOGEST_VITE_ALLOW_EXTERNAL=1`, `PROMOGEST_VITE_ALLOWED_HOSTS=preview.promogest.test`, and `PROMOGEST_VITE_ALLOWED_ORIGINS=https://preview.promogest.test` on `0.0.0.0:4182`:
- Disallowed `Host: evil.invalid`: `403`.
- Disallowed `Origin: https://evil.invalid` with allowed Host: `200` with `Access-Control-Allow-Origin: null` (absent).
- Exact allowed `Host: preview.promogest.test` + `Origin: https://preview.promogest.test`: `200` with `Access-Control-Allow-Origin: https://preview.promogest.test`.

### 4. Production Frontend Bundle Audit (`bundleAudit`)
Executed `npm run build` (`apps/local-web/dist/` generated and audited across all `.js`, `.html`, `.css` assets):
- Zero hits for `dev-api-middleware`, `createPromoGestDevApiPlugin`, `PROMOGEST_VITE_ONLY`, `/api/auth/preview-session`, `preview-session`, or `الدخول إلى مساحة المعاينة`.

### 5. Live Google AI Studio Edge Probes (`liveUrls`)
- Direct unauthenticated HTTP probes (no redirect follow) to `https://ais-dev-fgpxoqkwckwxubwh3zmsi7-89927942959.europe-west3.run.app/` on `/`, `/api/setup/status`, and `/api/auth/preview-session` all returned `302` (`Server: Google Frontend`, `Location: /__cookie_check.html?return_url=<REDACTED>`, `Content-Security-Policy: frame-ancestors 'self' https://*.google.com https://localhost.corp.google.com:26001;`, and `__SECURE-aistudio_auth_flow_may_set_cookies` cookie).
- Unauthenticated headless Chromium opening `ais-dev-*` redirected to `https://accounts.google.com/v3/signin/identifier` (`p1-14-ais-dev-edge-gate.png`).
- `https://ais-pre-fgpxoqkwckwxubwh3zmsi7-89927942959.europe-west3.run.app/` returned HTTP `404` (`Server: Google Frontend`).

## Remaining Operator / Platform Requirements (Not Proven Here)
- Google Cloud / AI Studio IAM member list and public-exposure audit (`allUsers` / `allAuthenticatedUsers` absence).
- Cloud Run ingress, VPC/firewall port ACLs, and verification that internal ports (`:5055`, `:5432`) are not exposed externally.
- Interactive Google-authenticated browser verification on `ais-dev-*` (confirming exact runtime `Host`/`Origin` and iframe behavior after Google sign-in).
- Owner/operator sign-off recording exact hostname/Origin in `docs/GOOGLE-AI-STUDIO-PREVIEW.md` if external preview is enabled.
