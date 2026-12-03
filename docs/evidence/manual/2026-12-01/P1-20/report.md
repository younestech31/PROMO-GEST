## Owner manual and pilot acceptance — current implementation accepted — 2 December 2026

The owner explicitly declared manual and pilot acceptance for the current P1-20 project-switcher/navigation implementation merged in PR #340. This decision applies to the eight acceptance checks in the current Manual Verification Register: one global switcher; preserved breadcrumbs/current title/module status/technical card; bilingual authorized project rows; Pin/Unpin and Directory placement; single sidebar navigation; keyboard/modal/focus behavior; Stay/Discard/Save and revoked-membership handling; and responsive AR RTL / FR LTR desktop/mobile presentation.

**Capability State:** `IMPLEMENTED_AND_VERIFIED`.  
**Task Status:** `Done` / **Verification State:** `Verified`.  
**Implementation:** PR #340 merged at `04e01e980a104871f1e6261599aed03773ef63bd`.  
**PR-head checks:** CI #2079 SUCCESS 5/5; CodeQL #677 SUCCESS 2/2.  
**Current-main checks:** `main` = `34da39e5de871fb8154e01d91734e80fffc2bb1b`; exact push CI #2111 SUCCESS 5/5 and CodeQL #690 SUCCESS 2/2 on this exact SHA.  
**Manual acceptance record:** the owner's explicit decision is preserved in the [Manual Verification Register](https://app.notion.com/p/42313e9ed36881e8a812fbc718bf5d22). No new screenshots/video or separate independent operator report was attached with this declaration; none is claimed.  
**Boundary:** acceptance is limited to P1-20. It does not authorize a Production rollout, use of institution data, accept P1-49 Gate G3, or close Phase 1.

This current acceptance addendum supersedes the historical pending-state source correction below. The earlier correction was valid at the time it was written; PR #340 subsequently merged the source-level fix, and the owner has now supplied the outstanding manual/pilot acceptance.

---

## Historical source-level correction addendum — superseded by PR #340 — 2 December 2026

The 1 December AI Studio run, its 23/23 recorded N-criteria, 24 retained screenshots and the owner's explicit acceptance of that uploaded evidence remain preserved as historical evidence. This addendum does not erase or re-date that acceptance.

A fresh source check on current main `ebebc457db8eefd6721d2ca1125e1a71d012d499` found that `OverviewView.tsx` still rendered the “Continue in Project / المتابعة في مشروع عقاري” section with its own `onOpenSwitcher` button, while `ErpShellLayout` also rendered the global header trigger. That is a second interactive switcher entry and conflicts with P1-20 Acceptance Criterion 1 (one switcher entry in the global header only). PR #332 was documentation-only and did not change this runtime source; therefore the accepted screenshot report alone cannot establish the current source-level single-entry condition.

The task was reconciled to **In Review / Pending**, capability **IMPLEMENTED_NOT_VERIFIED**, pending [PR #335](https://github.com/younestech31/PROMO-GEST/pull/335). The correction removes the duplicate OverviewView section, preserves the Project Directory routes, moves primary-project selection into a pure helper based only on server-authorized projects, hardens authenticated Ctrl/Cmd+K handling, and adds rendered Playwright coverage for the real `/` route in AR/FR at 1440×900, 390×844 and 375×812. PR-head and exact-main CI must pass before restoring Done/Verified.

# P1-20 — Project Switcher & Navigation Contract Verification Report (`N-01..N-23`)

> **Scope & Authority Notice:** Executed inside Google AI Studio against real `PromoGest.Api` (`Development`) + isolated disposable Cloud SQL PostgreSQL 18 database (`promogest_qa_20261201`, dropped after completion) and Chromium (`playwright-cli`) across all 4 required profiles (`AR-desktop 1440×900`, `AR-mobile 390×844`, `FR-desktop 1440×900`, `FR-mobile 390×844`). The owner explicitly directed on 1 December to accept this uploaded evidence and complete tasks whose criteria are met. This is owner acceptance for P1-20, not institutional release approval or Phase 1 closure.

## Summary

| Group | Criteria | Status | Evidence |
|---|---|---|---|
| A. Single switcher & sidebar | `N-01` .. `N-03` | `PASS` | `AR-desktop/N-01_N-03_workspace_header_sidebar.png` |
| B. Pin/Unpin, Recent & server reload | `N-04` .. `N-07` | `PASS` | `AR-desktop/N-04_pinned_in_overview.png`, `N-04_pinned_in_switcher.png`, `N-05_unpinned_in_switcher.png`, `N-06_recent_updated.png`, `N-07_reload_server_authorized.png` |
| C. Keyboard (`Ctrl/Cmd+K`, `Escape`), focus restore, server search | `N-08` .. `N-12` | `PASS` | `AR-desktop/N-08_ctrl_k_opened.png`, `N-09_ctrl_k_ignored_in_inputs.png`, `N-10_N-11_escape_focus_restored.png`, `N-12_N-22_switcher_server_search_mixed.png` |
| D. Project Directory separation, filter & authz | `N-13` .. `N-15` | `PASS` | `AR-desktop/N-13_N-14_directory_server_filter.png`, `N-15_unauthorized_project_blocked.png`, `p1-20-results.json` |
| E. Unsaved draft during project switch (shared with `P1-06`) | `N-16` | `PASS` (cross-referenced) | Cross-referenced to `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-14_project-switch-dirty-guard.png` |
| F. Membership revocation cleanup (shared with `P1-06`) | `N-17` | `PASS` (cross-referenced) | Cross-referenced to `docs/evidence/manual/2026-11-30/P1-06/ai-studio/M-20..M-23` |
| G. AR RTL / FR LTR, Desktop/Mobile, empty/loading/error, mixed-dir, search authz | `N-18` .. `N-23` | `PASS` | `AR-mobile/*` (3 PNGs), `FR-desktop/*` (2 PNGs), `FR-mobile/*` (2 PNGs), `AR-desktop/N-21_*`, `N-22_*`, `N-23_*`, `p1-20-results.json` |

**Result:** **23 / 23 criteria `PASS`** (21 newly executed here + 2 shared criteria `N-16`/`N-17` cross-referenced from `2026-11-30/P1-06`).  
**Capability State Assessment:** `IMPLEMENTED_AND_VERIFIED`; Task P1-20 and Gate G2 are **Done / Verified** after 23/23 criteria (21 new + 2 shared), 24 retained PNGs across four profiles, the owner's explicit evidence-acceptance direction on 1 December, and exact-main CI/CodeQL success (`a5e77cd0252f0d9a47921e302043483f86764f8c`). This does not approve production deployment or close Phase 1.

## Key Observed Metrics (`p1-20-results.json` + Visual Inspection)
- **`N-13` / `N-14`:** Filtered `/projects` directory by query `QA-MIX-001` and status `Commercialization`, issuing `GET /api/projects/directory?q=QA-MIX-001&status=Commercialization&page=1&pageSize=25` and rendering exact `1` matching row (`QA-MIX-001`).
- **`N-15`:** Non-member `qa.limited` attempting direct navigation to unauthorized project returned `/` with localized revocation/unauthorized alert (`hasUnauthorizedAlert: true`, `leaksCode: false`), while server returned `403` on `/api/projects/{id}`.
- **`N-23`:** Non-member `qa.limited` searching switcher for `QA-P49-003` triggered `GET /api/projects?q=QA-P49-003` -> `200 []` (`len: 2`), `emptyShown: true`, `leaksCode: false`.
- **Responsive & Bilingual (`N-18..N-20`, `N-22`):** `ar_mobile` (`390×844`) and `fr_mobile` (`390×844`) both reported `ws_overflow: false` and `sw_overflow: false`; `fr_html` verified `{ "dir": "ltr", "lang": "fr" }`. All 24 PNG screenshots were visually inspected cleanly.

## Cleanup
- Disposable database `promogest_qa_20261201` was dropped after verification; temporary credentials file deleted.

---

## Corrective Follow-Up Addendum (2026-12-02) — Duplicate Switcher Gap on `/` (`OverviewView`)

- **Coverage Gap Identified:** Review against `OverviewView` identified that the 2026-12-01 browser check asserted `headerCtrlKCount === 1` on `/projects/{id}/overview` and `/projects` without inspecting the organization home route `/`, which still rendered a secondary `"Continue in project"` switcher button (`"مبدّل المشروع (Ctrl+K)"` / `"Sélecteur projet (Ctrl+K)"`).
- **Corrective Action Taken (`P1-20` Follow-Up):**
  - Removed the duplicate `"Continue in project"` section, `onOpenSwitcher`, and `preferences` coupling from `OverviewView`, while preserving `primaryProjectId` resolution (`resolvePrimaryProjectId`: pinned → recent → authorized) in `AppContentRouter` so A–L module card destinations remain unchanged.
  - Preserved all Projects Directory entry points in the sidebar and `OverviewView` Quick Actions.
  - Refined the single top-bar switcher trigger in `ErpShellLayout` with subtle teal prominence and `aria-haspopup="dialog"`, wired explicit `dir="rtl"|"ltr"` from `ProjectSwitcherModal` to `Modal`, hardened `Ctrl+K`/`Cmd+K` against `Alt`/`Shift` and unauthenticated/forced-password states, and reset `switcherOpen` across unauthenticated session transitions.
  - Extended `projectNavigationChrome.test.ts` and CI Playwright checks (`tests/browser/phase0.py`) to assert zero duplicate switcher triggers on `/` as well as `/projects` and `/projects/{id}/overview` across AR RTL and FR LTR on desktop and mobile viewports.

