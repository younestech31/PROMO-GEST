# P1-49 — Project Directory Reliability Verification Report

> **Scope & Authority Notice:** Executed inside Google AI Studio against real `PromoGest.Api` (`Development`) + isolated disposable Cloud SQL PostgreSQL 18 database (`promogest_qa_20261201`, dropped after completion) seeded with **110 synthetic projects** (`QA-P49-001` .. `QA-P49-109` + `QA-MIX-001`). Automated browser verification does not replace **owner visual acceptance** (Gate G3 remains pending owner sign-off per `docs/PHASE-1-CLOSURE-GATES.ar.md`).

## Summary

| Scenario | Status | Verified Behavior (`p1-49-results.json`) | Evidence |
|---|---|---|---|
| Paging (`pageSize=25`, `1..5` pages, 110 unique items) | `PASS` | `totalCollected: 110`, `uniqueCollected: 110`; banners `"عرض 1–25 من 110 مشروع"` (`"صفحة 1 من 5"`) -> `"عرض 101–110 من 110 مشروع"` (`"صفحة 5 من 5"`) -> back `"عرض 76–100 من 110 مشروع"` | `AR-desktop/P149_ar_desktop_page1_of_5.png` |
| Page size changes (`50`, `100`, page 2 remainder `10`) | `PASS` | `rows50: 50`, `rows100: 100`, `rows100p2: 10` (`"عرض 101–110 من 110 مشروع"`) | `AR-desktop/P149_ar_desktop_pageSize100.png` |
| Server filtering & unsubmitted search draft isolation | `PASS` | Status filter `"صفحة 1 من 1"` (`"عرض 1–22 من 22 مشروع"`); paging with unsubmitted search draft sent `["/api/projects/directory?page=2&pageSize=25"]` (draft ignored until submit); submitted query `"QA-P49-01"` sent `?q=QA-P49-01&page=1&pageSize=25` -> `10` rows; unmatched query `NO_MATCH_9999` rendered clean empty state | `AR-desktop/P149_ar_desktop_empty_filter.png` |
| Loading, Error (no stale rows) & Retry recovery | `PASS` | `busyLoading: 1`; aborted directory fetch showed `staleRowsCount: 0` with pagination hidden/clean error; retry recovered `25` rows | `AR-desktop/P149_ar_desktop_loading.png`, `AR-desktop/P149_ar_desktop_error_no_stale_rows.png` |
| Post-edit page/filter preservation | `PASS` | Editing project on page 2 preserved `"عرض 26–50 من 110 مشروع"` and reflected `hasUpdatedName: true` | `p1-49-results.json` (`postEdit`) |
| 4-Profile RTL/LTR & Responsive (`AR/FR × Desktop/Mobile`) | `PASS` | `ar_mobile_cards: 25`, `ar_mobile_overflow: false`, `fr_desktop_overflow: false`, `fr_mobile_cards: 25`, `fr_mobile_overflow: false` | `AR-mobile/P149_ar_mobile_directory.png`, `FR-desktop/P149_fr_desktop_directory.png`, `FR-mobile/P149_fr_mobile_directory.png` |
| Membership isolation & zero-project viewer | `PASS` | `qa.limited` saw `2` -> `3` (after add) -> `2` (after removal); `qa.viewer` (0 projects) rendered clean empty state (`emptyTitle: 1`) | `AR-desktop/P149_limited_2_projects_isolation.png`, `AR-desktop/P149_viewer_0_projects_empty.png` |

**Capability State Assessment:** `IMPLEMENTED_AND_VERIFIED` technically in Development browser testing; Gate G3 (`P1-49`) remains pending **owner visual acceptance**.

## Cleanup
- Disposable database `promogest_qa_20261201` was dropped after verification; temporary credentials file deleted.
