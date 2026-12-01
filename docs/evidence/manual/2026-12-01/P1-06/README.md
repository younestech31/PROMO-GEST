## Final acceptance reconciliation — 1 December 2026

- Task status: **Done / Verified**; capability: `IMPLEMENTED_AND_VERIFIED` for the task's nine acceptance criteria.
- Owner direction on 1 December accepted the uploaded evidence bundle and instructed closing tasks whose criteria are met. Main exact SHA `a5e77cd0252f0d9a47921e302043483f86764f8c` passed CI #46645268587 (5/5) and CodeQL #46645268596 (2/2).
- M-01..M-03/M-05, M-10..M-17, M-20..M-23 and M-30..M-32 are supported by the retained browser evidence. M-04 is accepted through the real AppContentRouter test for inactive SYSTEM_ADMIN in AR/FR and the API's 401 denial; a live browser session for an inactive SYSTEM_ADMIN is intentionally impossible under the single-admin/security invariant and is not claimed.
- Current exact-main Browser artifact #46642670245 independently passed 4 profiles × 38/38 (152/152), including 36/36 embedded reservation-editor checks after Logout → Discard.
- This closes G1/P1-06 only. It does not close P1-05 Phase 1 gate, does not approve deployment/release, and does not enable F–J legal/tax workflows.

# P1-06 — Navigation Safety & Unsaved Drafts Reconciliation Note (`2026-12-01`)

> **No Re-Execution of Valid Prior Evidence:** Per baseline instructions, valid `P1-06` manual browser evidence captured on `2026-11-30` under `docs/evidence/manual/2026-11-30/P1-06/ai-studio/` (29 visually verified PNGs + `ai-studio-run-report.md`, **19 / 20 PASS** across `M-01..M-32`) was **not** modified or unnecessarily re-executed.

## Reconciled Findings Against `main @ acd837b9a28e552cc511099a3e55e9a63985e48f`

1. **Prior Real-Browser Coverage (`2026-11-30/P1-06/ai-studio/ai-studio-run-report.md`):**
   - `M-01..M-03`, `M-05`: `PASS` (protected routes `/admin/users`, `/admin/audit`, `/admin/diagnostics`, `/organization/parties` unmounted for unauthorized roles with zero protected API requests and localized AR RTL / FR LTR alerts).
   - `M-10..M-17`: `PASS` (dirty-form guard across sidebar, browser Back/Forward, project switcher, all 4 embedded editors, `beforeunload`, and network-failure retry with single `PUT`).
   - `M-20..M-23`: `PASS` (live membership revocation cleanup in same document, `localStorage` scrubbing, forced redirect home, post-reload clean state).
   - `M-30..M-32`: `PASS` (4 profiles AR/FR × Desktop/Mobile, zero horizontal overflow).
2. **`M-04` (`INCONCLUSIVE` in live API browser / `PASS` in unit tests):**
   - In the real API, `UserManagementService` enforces `SINGLE_SYSTEM_ADMIN_ONLY` (preventing creation of a second or deactivated System Administrator), and `AuthService` blocks login for any inactive user (`isActive=false` -> `401` + `AUTH_LOGIN_BLOCKED_INACTIVE`, visually shown in `M-04_inactive-login-blocked.png`).
   - Client-side guard behavior for `{ isSystemAdministrator: true, isActive: false }` in `canAccessRoute` is verified by automated unit tests (`apps/local-web/src/app/appContentRouter.test.ts`), included in today's `npm test` **232 / 232 `PASS`** run.
3. **Production HTTPS Corroboration:**
   - Additional isolated Production + loopback HTTPS (`nginx` `:8443`) verification for auth/session/SPA routing is documented in `docs/evidence/manual/2026-12-01/P1-16-P1-36-P1-38/p1-38-results.json` and `p1-38-prod-loopback-https.png` (there is no `report.md` in that directory).
4. **G1 disposition:**
   - Owner evidence-acceptance direction was recorded on 1 December; the task's criterion-level acceptance is complete and the exact-main CI/CodeQL are green. G1/P1-06 is Done / Verified. Phase 1 closure, institutional release scope and operator evidence remain separate.
