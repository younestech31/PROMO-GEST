# Final acceptance disposition — 1 December 2026 (reconciled 2 December)

**Current task status: Done / Verified. Capability: `IMPLEMENTED_AND_VERIFIED` for the nine P1-06 acceptance criteria.** This final disposition supersedes the earlier point-in-time `In Review / Pending` statements retained below; those historical run notes are preserved and are not the current task state.

- The owner explicitly accepted the uploaded P1-06 evidence on 1 December and directed closure of criteria-met tasks. The live Notion task is Done / Verified.
- The final retained evidence is [the 1 December P1-06 reconciliation report](evidence/manual/2026-12-01/P1-06/README.md): M-01..M-03/M-05, M-10..M-17, M-20..M-23 and M-30..M-32 are supported by retained browser evidence. M-04 is accepted through the actual AppContentRouter AR/FR inactive-SYSTEM_ADMIN route test and the real API's 401 inactive-login denial; no impossible live session for an inactive SYSTEM_ADMIN is claimed.
- Browser artifact [#46642670245](https://github.com/younestech31/PROMO-GEST/actions/runs/46642670245) passed four profiles × 38/38 (152/152), including 36/36 embedded reservation-editor checks after Logout → Discard.
- Merge SHA `5bb78545599ce6a8e4cc99c3ee41e0cd147b5cd7` has successful frontend, documentation, .NET 10/PostgreSQL 18, Windows and Production HTTPS workflow checks; CodeQL C# and JavaScript/TypeScript both passed. Push CI [#46670878717](https://github.com/younestech31/PROMO-GEST/actions/runs/46670878717) completed SUCCESS.
- This closes G1/P1-06 only. It does not close P1-05 phase closure, approve production deployment, or enable unreviewed legal/tax workflows. Other Phase 1 and release gates remain independent.

---

# P1-06 — Navigation acceptance reconciliation

30 November 2026 — **In Review / Pending; AI Studio evidence reconciled, authorised manual acceptance remains open**.

Live Notion task: `41b13e9e-d368-8138-b03c-c58a16acc25b`, reread on this date,
including all nine acceptance criteria and non-goals. Phase 1 only; no backend,
schema, policy, deployment or F–J business implementation changes.

## Google AI Studio run — 30 November 2026 (reconciled evidence, not promotion)

Permanent evidence: [run report](evidence/manual/2026-11-30/P1-06/ai-studio/ai-studio-run-report.md) and the 29 PNG files in the same directory. The report's blob SHA is `33831e3a87cb2ad2edb677af3d3e295738b2f1b2`.

- Run `p106-aistudio-20261130T1505Z`, 15:05–15:16 UTC. Real ASP.NET Core 10 API on loopback, isolated Vite UI, PostgreSQL 18 disposable database `promogest_p106_20261130`, synthetic QA data only; the temporary database and processes were removed after the run.
- Chromium/Playwright, four profiles: Arabic RTL desktop (1440×900), Arabic RTL mobile (390×844), French LTR desktop (1440×900), French LTR mobile (390×844). Result: 20 cases, 19 PASS, 0 FAIL, one inconclusive (`M-04`).
- `M-01..M-05`: denied protected routes for Finance/Viewer; bilingual refusal; authorized Director/SYSTEM_ADMIN positive controls. `M-02` no-fetch assertion is based on Playwright request events and Performance resource entries, not the screenshot.
- `M-10..M-17`: dirty guard Save/Discard/Stay, retained draft on Stay, zero writes on Discard, Back/Forward, project switch, embedded Structure/Customers/Reservations/Documents, native `beforeunload`, and injected transport failure followed by one successful `PUT 200` retry.
- `M-20..M-23`: actual membership deletion (`200`), next project read denied (`403`), same-document stale card/pin/recent cleanup, return to organization workspace, and no restored project after full reload.
- `M-30..M-32`: AR RTL/FR LTR desktop/mobile and measured absence of horizontal overflow.

**Boundaries and evidence quality.** The report pins application source to `8e565c71b056655701f566fe0bc3618cc97f362c`; the Git comparison to evidence deposit `7daeb6bdbbf667a95c944f270411291336350d20` shows no intervening `apps/` or `src/` changes. The AI Studio checkout did not contain `.git`, so this is the report's recorded source pin, corroborated by the repository diff, not a locally derived checkout SHA. This is automated browser integration evidence in Development against disposable PostgreSQL 18, not human operator sign-off on an institutional installation.

`M-04` remains inconclusive for a live browser session: the real API correctly prevents login for `isActive=false`. Independently, `apps/local-web/src/utils/appContentRouter.test.ts` renders the actual router for an inactive SYSTEM_ADMIN in both AR/FR and asserts that all protected routes show the denial without protected content or any fetch. Do not turn the impossible live-login setup into a fabricated PASS or a product defect.

The image ledger contains two byte-identical pairs: `M-01_users-unauthorized.png` = `M-02_audit-unauthorized-no-fetch.png`, and `M-10_dirty-guard-dialog.png` = `M-30_ar-rtl-desktop.png`. Therefore the M-02 network claim rests on the report's Playwright telemetry, not an independent screenshot; M-30 desktop is not an independent image capture. The remaining screenshots and the report's separate measurements remain as recorded.

## Production HTTPS browser matrix — exact push-run evidence on 30 November 2026

The push-triggered workflow [CI #46450806989](https://github.com/younestech31/PROMO-GEST/actions/runs/46450806989) completed SUCCESS on the exact code/lockfile-fix SHA `8584fe7e3740018eae19e54bd06098bd409b2ae7`. Its .NET/PG18 job completed the isolated Production HTTPS staging/restart test for all four profiles, published evidence, then completed the full database/storage/Data Protection restore drill. The evidence artifact is `staging-https-evidence` (artifact ID `15395175636`).

I inspected all four profiles' JSON results in the artifact. Each `result.json` records `status=PASS`, and each `navigation-dirty-settings.json`, `navigation-revocation.json`, and `navigation-embedded.json` has every check true:
- Per profile: dirty settings 11/11; membership revocation/cache cleanup 8/8; embedded C/D/E/K navigation 38/38.
- Aggregate across AR/FR × Desktop/Mobile: 228 true automation check flags (44 + 32 + 152), with no false/missing check flags.
- Each profile also confirms HTTPS headers, no Development preview endpoint, protected bootstrap, CSRF rejection, secure session cookie, document upload and integrity after restart, encrypted Data Protection keys, single-org/admin constraints, budget access regression and logout/session revocation.

The same SHA's [CodeQL #46450819416](https://github.com/younestech31/PROMO-GEST/actions/runs/46450819416) passed 2/2. The separate PR-event workflow's first attempt [CI #46450819402](https://github.com/younestech31/PROMO-GEST/actions/runs/46450819402) failed once in the Production AR/Desktop Reservations embedded-project-return stage; the same helper files are byte-identical to the prior green baseline. The exact failed .NET/PG18 job was rerun without source modification and is currently pending; do not mark PR-head CI complete until that run ends successfully.

This is a developer-led isolated HTTPS rehearsal using disposable PostgreSQL 18 and synthetic identities, not an institutional on-premises operator acceptance. It materially strengthens the automated P1-06 evidence but does not replace the authorized human UI tester's Manual Verification Register sign-off.

This run materially closes the previously unproven automated scenarios for routes, dirty navigation, embedded forms, revocation and AR/FR responsive behavior. It does **not** close the authorised UI tester's manual staging/test acceptance recorded in the Manual Verification Register. Keep `P1-06` at `In Review / Pending`, capability `IMPLEMENTED_NOT_VERIFIED`; do not mark it Done/Verified or close Phase 1 from this run alone.

## Current reconciliation (supersedes pending statements below)

[Criterion-by-criterion reconciliation](PHASE-1-ACCEPTANCE-RECONCILIATION.ar.md)
maps the nine live criteria. P1-01/P1-35 remain owner-accepted; P1-02 is
Deferred by final owner decision, not In Progress.

`apps/local-web/src/utils/appContentRouter.test.ts` exercises the actual
`AppContentRouter` in AR/FR: protected routes do not mount for unauthorized or
inactive SYSTEM_ADMIN actors and issue no fetch; permitted audit access mounts
the reader, then revocation removes it and ignores a late result. The Google AI
Studio report linked above adds real API/PG18 browser evidence for the same
source baseline, including the actual revocation and dirty-navigation paths.

The browser report is 19/20 PASS with M-04 inconclusive, not a human sign-off.
The two duplicate image pairs are explicitly identified above. The remaining
task gate is the authorised UI tester's manual staging/test acceptance; do not
reopen already-verified task scopes or infer Phase 1 closure from this evidence.

## Bounded next slice: failed Save & Continue

`tests/browser/phase0.py` already executes actual App routing against ASP.NET Core
and PostgreSQL 18 in AR/FR desktop/mobile. The new regression extends its dirty
organization-profile Back navigation, not a duplicate router implementation:

1. Keep an unsaved legal-name draft and a pending Back action.
2. Abort only this page's organization PUT with `internetdisconnected`. This is
   **injected transport failure**, not an actual infrastructure outage. Other
   requests and the independent API context remain connected.
3. Require the error alert, open confirmation, enabled retry, original route and
   intact draft. Independently read `/api/auth/me` to prove storage is unchanged.
4. Capture `p1-06-save-failure-guard.png` in the disposable CI artifact.
5. Remove interception in `finally`; retry the same pending action against the
   real API, require PUT 200, prior history route, and persisted name via API.
6. Restore the original synthetic organization fixture and assert zero uncaught
   errors on this test's page. Existing Forward Stay/Discard assertions remain.

**Execution state:** source7bc08db [CI46071842100](https://github.com/younestech31/PROMO-GEST/actions/runs/46071842100)
**FAIL** in the four-profile Development browser step; Production/restore/export
were not reached. Docs/frontend/Windows PASS; [CodeQL46071842057](https://github.com/younestech31/PROMO-GEST/actions/runs/46071842057)
PASS2/2. The authored test called nonexistent Python `Page.expect_request_failed`.
Confirmed against the Playwright Python API; replaced with supported
`Page.expect_event('requestfailed', predicate=...)`. Scoped sanitized source/type
annotations now diagnose failures without request/cookie/draft values. Full logs
could not be retrieved through this sandbox's network allowlist; the exact runtime
traceback is not claimed. The API-contract defect is independently demonstrable.
**Corrected source `ab46ed962a0524b9961029314787c7fad8ad633b`:**
[CI46072434925](https://github.com/younestech31/PROMO-GEST/actions/runs/46072434925)
**PASS5/5**, [CodeQL46072434930](https://github.com/younestech31/PROMO-GEST/actions/runs/46072434930)
**PASS2/2**. The complete four-profile Development browser step executed the
failed-save/retry assertions; full PG18, Production HTTPS/restart, restore and
export also passed. [Failure and correction job/critical-step archive](evidence/p1-06-navigation-2026-11-27/checks.json).

Follow-up adds `test_navigation_playwright_contract.py` before the browser loop,
using the **actual pinned Playwright1.56.0 Page class** with AST/signature checks,
not unrestricted mocks. **Local4/4 PASS**, including rejection of the original
nonexistent method and an unsupported keyword. These are API-contract tests, not
browser behavior proof. Final head4b188c4 CI46073355406 PASS5/5 and CodeQL46073355474 PASS. PR286 merged as64c53cf; independent exact-main46074892454 PASS5/5 and CodeQL46074892506 PASS.
Python syntax, local frontend118/118 and TypeScript PASS; no local browser/.NET/PG18
execution is claimed. No new screenshot is imported or visually accepted; the CI
artifact screenshot illustrates the retained confirmation, not API persistence.

## Bounded slice: real membership revocation — source CI PASS

`tests/browser/navigation_revocation.py` runs after budget assertions in the existing
Development and Production HTTPS four-profile loops, reusing real synthetic actor
sessions and the disposable database safety guard. It grants a replacement manager
before revoking the original manager, preserving last-manager protection. It pins
and records recent access, navigates to organization through the sidebar, then clicks
the **cached** project card after API revocation. A same-document sentinel prevents
reload from masquerading as in-memory cache cleanup. Assertions require real403,
return to organization, removal of the cached card and both preference entries,
no project in list/directory, preserved authentication/organization and no pageerror.
The original membership/capabilities are restored in `finally`, then real access
is positively rechecked. No route interception, SQL or runtime policy change.

**Executed source `0f514c8a7e245075be43031787d15b5b8c91bd95`:**
[CI46075259775](https://github.com/younestech31/PROMO-GEST/actions/runs/46075259775)
**PASS5/5**, [CodeQL46075259741](https://github.com/younestech31/PROMO-GEST/actions/runs/46075259741)
**PASS**. All eight PR rollup checks SUCCESS. The actual four-profile Development
and Production HTTPS/restart loops completed this helper; full PG18, restore and
Production evidence export also PASS. The same-document marker remains true through
cached-card navigation and server denial, so a reload cannot substitute for cleanup.
Local safety2/2, actual pinned Playwright Page contract5/5 and existing budget
helper7/7 also PASS; those local tests alone are not browser proof.

The browser helper writes JSON `navigation-revocation.json` and screenshot
`p1-06-revoked-project-cleanup.png` into each profile's existing CI output directory.
These files are **not imported or visually reviewed** in this checkout. Run success
establishes the executed assertions, not screenshot authenticity review or an
institutional deployment. [Archived jobs and exact steps](evidence/p1-06-navigation-2026-11-27/checks.json).
Final sourcea4809a1 CI46076231175 PASS5/5 + CodeQL46076231298 PASS; PR287 merged as0378e19. Independent exact-main46077867862 PASS5/5 and CodeQL46077867845 PASS, not inherited from head results. This closes only the bounded
same-document revocation regression, **not full P1-06 acceptance**.

## Bounded slice: dirty project settings — source CI PASS

`tests/browser/navigation_dirty_settings.py` follows the revocation helper in the
same four-profile Development and Production HTTPS loops, reusing the director
session before deliberately logging it out. The extra project is created by that
actor through the real API, only in the allowlisted disposable CI databases.

| Action | Options/assertions executed in source da6068b |
|---|---|
| Internal project section | Stay preserves route/draft; Discard returns to overview, no persisted write; reopening settings reconstructs the original value |
| Explicit project switcher | Stay preserves original project/draft; Save requires real PUT200 before opening the second project; return reconstructs the saved name |
| Native reload and tab close | Actual Chromium beforeunload event, dismissed; original document marker/route/draft remain; no claim of custom Save/Discard or OS crash recovery |
| Logout | Stay retains real authenticated session/draft without persistence; Save requires PUT200 and logout204, login surface, actor API401 and independent stored-name equality |
| Cleanup | Administrator restores only the synthetic name with a fresh concurrency stamp and null financial field, preserving hidden budget semantics; zero pageerror |

**Executed source `da6068b74ab0beea3a8f734905abd61a00662809`:**
[CI46078167003](https://github.com/younestech31/PROMO-GEST/actions/runs/46078167003)
**PASS5/5**, [CodeQL46078167004](https://github.com/younestech31/PROMO-GEST/actions/runs/46078167004)
**PASS**; all eight PR checks SUCCESS. The full Development and Production HTTPS
four-profile flows, restart, PG18, restore and export passed. Both real beforeunload
prompts were dismissed without document replacement; both required real settings
PUTs returned200, logout returned204 and subsequent actor `/auth/me` returned401.
Independent admin read verified persistence and finally restoration.

Two screenshots (`p1-06-dirty-project-switch.png`, `p1-06-dirty-logout.png`) and
`navigation-dirty-settings.json` were written in the successful CI execution path.
They are **not imported or visually reviewed here**; screenshots illustrate dialogs,
not proof of server-side writes/revocation by themselves. Local safety3/3, actual
pinned Playwright contract6/6, budget helpers7/7 and baseline12/12 also PASS; those
local checks alone are not browser evidence. [Exact-run archive](evidence/p1-06-navigation-2026-11-27/checks.json).
Final sourcecf64368 CI46079034309 PASS5/5 + CodeQL46079034339 PASS; PR288 merged asc3826dd. Independent exact-main46080260786 PASS5/5 and CodeQL46080260781 PASS, not inherited from head results.
The second synthetic project remains only in the disposable CI database. Native
Leave/actual close acceptance, logout Discard and embedded forms are not claimed.
Full P1-06 remains In Review / Pending, including final protected-view mapping.

## Bounded slice: embedded C/D/E/K drafts — prior source PASS, newer native-close failure

`tests/browser/navigation_embedded.py` follows the existing helper flows on the
allowlisted Development and Production HTTPS disposable four-profile databases.
It reuses the administrator session without logging it out, adding actors, granting
permissions or submitting business mutations. One extra test page per editor:
structure building code, new customer name, reservation expiry and document description.

Each incomplete draft must reach the App's global guard on internal navigation,
logout and real Back. Stay retains the document marker/draft/session; shell Save
must be **absent**, because embedded editors have no shell save callback. Back
Discard followed by Forward reconstructs a clean editor, with all four real API
collections unchanged. Accepting native reload Leave must replace the document
and reset the draft; accepting native tab-close Leave must actually close the
extra page without revoking the shared session. A page-request observer rejects
any API mutation, and independent snapshots/organization/pageerror checks remain.
Native behavior is Chromium-controlled, not a fake custom prompt or crash recovery.

Four `p1-06-embedded-{structure,customers,reservations,documents}-guard.png` files
and `navigation-embedded.json` are written by the successful CI helper, **not
imported or visually reviewed here**. Local safety4/4, actual pinned Playwright
contract7/7, budget helpers7/7 and baseline12/12 PASS; those checks alone are not
browser proof. [Artifact metadata, not screenshot bytes](evidence/p1-06-navigation-2026-11-27/artifact-references.json). Logout Discard
and embedded project-switch combinations are separate remaining acceptance work;
full P1-06 remains In Review / Pending.

**Original source2613e9b:** CI46080562866 **FAIL** in Development browser step;
Production/restore/export not reached. Sanitized check annotation pinpoints
`navigation_embedded.py:127`, AR/mobile structure, `TimeoutError`. The test clicked
header `Close menu` while the drawer overlay covered it. The shell exposes a
visible `Close navigation menu` backdrop; correction uses that actual user control,
not force-click or runtime/UI changes. Original CodeQL46080562879 PASS. Corrected
source `895db762e3350d4da8cf812ef0b49c4a34e4dfe7`:
[CI46081239621](https://github.com/younestech31/PROMO-GEST/actions/runs/46081239621)
**PASS5/5**, [CodeQL46081239649](https://github.com/younestech31/PROMO-GEST/actions/runs/46081239649)
**PASS**; all eight rollup checks SUCCESS. Actual C/D/E/K embedded helper completed
all four AR/FR desktop/mobile Development and Production HTTPS profiles, with
PG18/restart/restore/export also PASS. Each editor required absent shell Save,
retained dirty state/session on Stay, real Back Discard and clean Forward, native
reload document replacement and native tab-close event on Leave, unchanged four
API collections, no page API mutation requests and no pageerror. This is not OS
crash recovery or complete action/option Cartesian acceptance. **Newer head a75c2c7:** CI46082246641 **FAIL** in Production HTTPS;
Development four profiles passed, but Production stopped at AR/desktop structure
`navigation_embedded.py:166` (`Error` entering native-close expectation). CodeQL
46082246588 PASS. This newer failure supersedes any assumption of repeatable
whole-head success from895db76; merge was held until the corrected exact head passed. Sanitized annotations provide stage/type
only; full traceback and exact browser error are not claimed.

Correction introduces a real App guard/Stay handshake before each native action,
including after reload, so child `fill` is not treated as proof that App dirty
state/beforeunload is ready. This is a synchronization hypothesis to verify, not
an asserted runtime root cause. No sleeps/retries, synthetic unload, force clicks
or runtime changes. Static stage/page-closed diagnostics added; local safety5/5
and actual Playwright contract7/7 PASS. Corrected exact head125483e:
CI46083214275 **PASS5/5**, CodeQL46083214283 **PASS**, all eight checks SUCCESS.
Actual helper completed all four Development and Production HTTPS profiles;
PG18/restart/restore/export PASS. PR289 merged at23:44:08Z with exact head guard
into main `e54bde14b74cd86d0c8688fddbb921efccc6fd92`. Independent exact-main
CI46084131355/CodeQL46084131309 pending; not inherited from head success. [Exact-run job/step archive](evidence/p1-06-navigation-2026-11-27/checks.json).

The previous settings sourcecf64368 artifact metadata (run46079034309) is readable,
but artifact binary download redirects to a host unavailable from this workspace
and returned EOF. No screenshot import/review is claimed; no signed redirect URL
or credentials are stored in evidence. This does not change the executed CI results.

## Embedded project switching — exact-main CI PASS

The actual C/D/E/K Playwright helper in `tests/browser/navigation_embedded.py` runs inside
`project_budget.py`, invoked by both the Development `phase0.py` flow and Production
HTTPS `staging.py` flow. On every embedded editor it selects the second project through
the visible shell switcher and checks Stay, Discard, return to the original project,
fresh editor state, unchanged source API collections, and no page business writes.

**Executed on exact main SHA `5add2fecc6b0c0079cb7d02ae6f8b7f3bea0b479`:**
[Main CI 46378436149](https://github.com/younestech31/PROMO-GEST/actions/runs/46378436149)
**PASS5/5**, including .NET 10/PostgreSQL 18, Development/Production four-profile
browser fixtures, restore and Production HTTPS evidence export.
[Main CodeQL 46378436198](https://github.com/younestech31/PROMO-GEST/actions/runs/46378436198)
**PASS2/2**. This is CI-executed browser evidence on the merged main SHA, not an
institutional/manual operator signature or screenshot visual-review claim.

## Embedded Logout → Discard — merged; exact-main automation verified

PR #319 merged at commit `831265fba4cf6d96ac79b52f56095916eaf1e482`. Its
`tests/browser/navigation_embedded.py` helper exercises Logout → Discard for each
embedded C/D/E/K editor using a separate authenticated BrowserContext with
`service_workers='block'`; only `POST /api/auth/logout` is aborted.

1. The real App dirty guard appears with Stay/Discard and no shell Save.
2. Discard clears the embedded draft before logout confirmation; both the request
   and browser `requestfailed` event are asserted independently.
3. The user-facing retry/error state appears; the page stays on the editor, the
   persisted value is restored, and the shared session remains valid because the
   server did not confirm logout.
4. The page can navigate away and reopen a clean editor; Structure, Customers,
   Reservations and Documents API snapshots remain unchanged, with no business
   mutation issued by the page.
5. The helper is invoked in AR/FR × desktop/mobile on Development and Production
   disposable fixtures.

**Exact-main automation evidence:** main SHA
`073c3f0339cba4ceb1c773fec873de04fd60338a` passed
[CI #46437559783](https://github.com/younestech31/PROMO-GEST/actions/runs/46437559783)
**5/5** and [CodeQL #46437559623](https://github.com/younestech31/PROMO-GEST/actions/runs/46437559623)
**2/2**. The .NET/PG18 workflow completed the Development and Production four-profile
browser flows, Production HTTPS staging/restart, evidence export and full restore
drill. This supersedes the stale pending statement in the earlier branch note.

**Boundary:** the embedded test intentionally proves failure recovery while the
server has not confirmed logout; it does not claim that this failed request revokes
the session. The separate successful logout path in `phase0.py` requires HTTP 204
and then `GET /api/auth/me = 401`. The injected failure is not a production
outage and no production/Cloud SQL business data or authorization policy is changed.
This closes the automation scenario only, not the authorised manual staging/test
acceptance or full P1-06 task.


## Nine-criterion evidence inventory (reconciled 30 November 2026; not promotion)

| Live criterion | Current implementation / evidence | Remaining acceptance work |
|---|---|---|
| Complete ProjectWorkspaceView contract / strict TS | `AppContentRouter` and `ProjectWorkspaceView` in `apps/local-web/src/app/App.tsx`; frontend TypeScript/check/build and static-host checks in CI | No identified source defect in this criterion; retain final exact-main CI evidence and the authorised manual staging/test pass |
| Protected views never mount for unauthorized routes | `canAccessRoute` runs before protected view rendering; `appContentRouter.test.ts` exercises the actual router in AR/FR for finance/unauthorized and inactive SYSTEM_ADMIN, no protected DOM and no fetch. AI Studio `M-01..M-05` adds Finance/Viewer denials, Playwright no-fetch telemetry and authorized positive controls | `M-04` live inactive login is not testable because AuthService rejects inactive login; route behavior is independently tested. Authorised manual staging/test acceptance remains |
| Dirty state; Back/Forward/internal/project/logout/reload/close | AI Studio `M-10..M-17` proves Stay/Discard/Save, Back/Forward, project switch, embedded C/D/E/K Stay/Discard, native `beforeunload`, and one failed-save/one successful retry. Existing `navigation_dirty_settings.py`, `navigation_embedded.py`, and `phase0.py` browser helpers cover settings and embedded logout flows in CI; embedded editors do not falsely offer a global Save | No claim that every option/action Cartesian combination ran in one script. Native prompts are browser-controlled. Authorised manual staging/test acceptance remains |
| Revoked access removes cache/pinned/recent and returns home | AI Studio `M-20..M-23` exercises real membership DELETE 200, subsequent project GET 403, same-document stale card and preferences cleanup, home return and reload. `navigation_revocation.py` is also covered by the four-profile browser fixture | This is server revalidation, not immediate push invalidation. Authorised manual staging/test acceptance remains |
| One API/CSRF/registry/route/localization implementation | `core/api/apiClient.ts`, `app/routeRegistry.ts`, `core/modules/registry.ts`, `core/localization/translations.ts`; `frontendArchitecture.test.ts` and actual router tests enforce the boundaries | No parallel implementation is proposed; preserve regression tests |
| F–J planned APIs explicit; no-op actions removed; legal review | `createPlannedEndpointRejection` returns `501 MODULE_PLANNED`; architecture/catalog tests keep F–J `PLANNED` and unenabled | Qualified Algerian legal/tax review remains independent; do not enable operational rules |
| Incidental repair scripts removed | Prior complete tracked-tree inventory at `4743715fd946ba53f75c23d5a45b6fc621ddcc21` covered 1,346 paths. No application source changes were introduced between the pinned 8e565 source and this evidence deposit | Inventory scope remains tracked files at that SHA; no claim about untracked or external runtime files |
| npm/static-host/automated/PR checks pass | PR #324 restores the exact prior `package-lock.json` with unchanged `package.json`. Push-triggered CI #46450806989 passed all jobs on exact head `8584fe7…`, including the four-profile Production HTTPS/restart and full restore drill; CodeQL #46450819416 passed 2/2. The first PR-event CI #46450819402 attempt failed once during the Production AR/Desktop embedded Reservations return path; the .NET/PG18 job-only rerun is still pending. Exact-main checks will be recorded after merge | Do not call this criterion complete until the PR-event rerun, merge, and post-merge CI/CodeQL on exact main SHA succeed |
| Truthful docs; D-013 design; Phase 1 in progress | This run report, the evidence index above and the Arabic acceptance reconciliation record both results and limits. D-013 remains a design decision; Phase 1 remains `IN_PROGRESS` | P1-06 manual sign-off and independent Phase 1 closure gates remain separate |
## Original image provenance reconciled (not a new run)

The [26-Nov report](evidence/manual/2026-11-26/P1-06/README.md) now explicitly
withdraws its unsupported cryptographic workspace claim and retains the malformed
39-character source string in a correction appendix. GitHub API confirms deposit
`73a06493241876c35b9f20b2a93ff4d52b3ae909` has exactly one parent,
`a4e1f6daa8828d01d481900f1051dcc335da7e25`. That is a corrected recorded
baseline, not independent attestation of the NO_GIT execution checkout.

All six original PNG Git blobs match the deposit; image decoding, SHA-256, sizes
and dimensions are archived in the [index](evidence/manual/2026-11-26/P1-06/reconciliation-2026-11-27.json).
All six were visually reopened: four AR/FR desktop/mobile confirmations contain
Save/Discard/Stay within the viewport, AR desktop profile shows the synthetic saved
trade name, FR desktop project overview shows `Alger Centre QA`. The old header
switcher is historical UI, not a new-source capture. These images do not prove
beforeunload, failed-save, membership revocation or API/SQL persistence by themselves.
No full P1-06 promotion or new browser execution is inferred from reconciliation.

## Independent constraints

P1-11 still requires actual authorized local data preflight/migration evidence;
a synthetic rehearsal cannot stand in for that. P1-14 still requires actual
Google AI Studio hostname/Origin/ingress evidence, not an Arena preview substitute.
P1-08 owner policy is resolved and implemented on main by PR #314/#317; phase-closure P1-05 stays blocked. Municipality,
legal/accounting/institution/release approvals and Phases 2–5 gates are unchanged.
