## Owner gate status correction — 2 December 2026

The technical supporting evidence is now reconciled and the automated test slice is merged in [PR #333](https://github.com/younestech31/PROMO-GEST/pull/333). Its PR-head CI/CodeQL passed 13/13, including the Development-only HTTP 503 → cleared rows/pagination → Retry 200 browser scenario and all four Production HTTPS export profiles. Exact-main CI on `0fd78bae1f6c01e0f5be7ff7bc56ad392fa1ac16` is still running.

**No owner Gate G3 approval has been recorded.** The previous `IMPLEMENTED_AND_VERIFIED` label was too strong for the task-level capability because the required owner acceptance remains outstanding. The correct state is `IMPLEMENTED_NOT_VERIFIED`; the task remains In Review / Pending and must not be closed until Gate G3 is accepted.

# P1-49 — Project Directory Reliability Verification Report

> **Scope & Authority Notice:** Executed inside Google AI Studio against real `PromoGest.Api` (`Development`) + isolated disposable Cloud SQL PostgreSQL 18 databases (`promogest_qa_20261201`, 110 synthetic projects `QA-P49-001`..`109` + `QA-MIX-001`, dropped after completion; plus `promogest_p49_qa_20261202` on 2026-12-02, 30 synthetic projects `QA-P49-001`..`030`, dropped after completion, for the synchronized discriminating error/retry rerun). Supporting AI Studio browser verification is complete; final Gate G3 / P1-49 acceptance belongs to the project owner.

## Summary

| Scenario | Status | Verified Behavior (`p1-49-results.json`) | Evidence |
|---|---|---|---|
| Paging (`pageSize=25`, `1..5` pages, 110 unique items) | `PASS` | `totalCollected: 110`, `uniqueCollected: 110`; banners `"عرض 1–25 من 110 مشروع"` (`"صفحة 1 من 5"`) -> `"عرض 101–110 من 110 مشروع"` (`"صفحة 5 من 5"`) -> back `"عرض 76–100 من 110 مشروع"` | `AR-desktop/P149_ar_desktop_page1_of_5.png` |
| Page size changes (`50`, `100`, page 2 remainder `10`) | `PASS` | `rows50: 50`, `rows100: 100`, `rows100p2: 10` (`"عرض 101–110 من 110 مشروع"`) | `AR-desktop/P149_ar_desktop_pageSize100.png` |
| Server filtering & unsubmitted search draft isolation | `PASS` | Status filter `"صفحة 1 من 1"` (`"عرض 1–22 من 22 مشروع"`); paging with unsubmitted search draft sent `["/api/projects/directory?page=2&pageSize=25"]` (draft ignored until submit); submitted query `"QA-P49-01"` sent `?q=QA-P49-01&page=1&pageSize=25` -> `10` rows; unmatched query `NO_MATCH_9999` rendered clean empty state | `AR-desktop/P149_ar_desktop_empty_filter.png` |
| Loading, Error & Retry recovery | `PASS` (reconciled) | Synchronized discriminating rerun (`discriminatingErrorRerun`): after loading page 1 (`25` of `30` rows), clicking `التالي` with `GET /api/projects/directory?page=2&pageSize=25` returning `500` rendered `[role="alert"]` + `"إعادة المحاولة"`, `aria-busy="false"`, `tbodyTrCount: 0`, `articleCount: 0`, `emptyH2CountInsideCard: 0`, `paginationNavCount: 0`, and `dirCardInnerText: ""`. Note: visual inspection of both `P149_ar_desktop_error_no_stale_rows.png` and `P149_ar_desktop_error_discriminating.png` confirms no stale rows and no pagination controls appear during directory error (correcting earlier inaccurate text/JSON claims that pagination remained visible; `ProjectsAccessView.tsx` sets `totalCount(0)` on error). Clicking `"إعادة المحاولة"` returned `200`, cleared `[role="alert"]`, and rendered page 2 (`5` rows, `"عرض 26–30 من 30 مشروع"`). | `AR-desktop/P149_ar_desktop_loading.png`, `AR-desktop/P149_ar_desktop_error_no_stale_rows.png`, `AR-desktop/P149_ar_desktop_error_discriminating.png`, `AR-desktop/P149_ar_desktop_retry_recovered.png`, `p1-49-results.json` |
| Post-edit page/filter preservation | `PASS` | Editing project on page 2 preserved `"عرض 26–50 من 110 مشروع"` and reflected `hasUpdatedName: true` | `p1-49-results.json` (`postEdit`) |
| 4-Profile RTL/LTR & Responsive (`AR/FR × Desktop/Mobile`) | `PASS` | `ar_mobile_cards: 25`, `ar_mobile_overflow: false`, `fr_desktop_overflow: false`, `fr_mobile_cards: 25`, `fr_mobile_overflow: false` | `AR-mobile/P149_ar_mobile_directory.png`, `FR-desktop/P149_fr_desktop_directory.png`, `FR-mobile/P149_fr_mobile_directory.png` |
| Membership isolation & zero-project viewer | `PASS` | `qa.limited` saw `2` -> `3` (after add) -> `2` (after removal); `qa.viewer` (0 projects) rendered clean empty state (`emptyTitle: 1`) | `AR-desktop/P149_limited_2_projects_isolation.png`, `AR-desktop/P149_viewer_0_projects_empty.png` |

**Capability State Assessment:** `IMPLEMENTED_NOT_VERIFIED` (supporting AI Studio browser & backend suite complete, but owner Gate G3 acceptance remains pending; keep the task In Review / Pending). The synchronized discriminating browser rerun resolved the prior documentation conflict and matches `ProjectsAccessView.tsx` and `projectDirectoryRequests.test.ts`: directory load errors clear stale project rows, clear `totalCount` (hiding pagination), avoid masquerading as the empty-projects state, and recover cleanly upon retry.

## Cleanup
- Disposable databases `promogest_qa_20261201` and `promogest_p49_qa_20261202` were dropped after verification; temporary credentials and staging directories were removed.
