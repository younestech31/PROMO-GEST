## Current operating checkpoint — PR #376 merged (repair work landed in PR #375, baseline advanced, freshness rule made merge-stable) — 12 December 2026

- **Verified live source:** GitHub `main` is now `f464f5ce445b33f3c1633dcc7253423af65e4369`, the merge of [PR #376](https://github.com/younestech31/PROMO-GEST/pull/376) (12 December 2026), which records the repair work merged in [PR #375](https://github.com/younestech31/PROMO-GEST/pull/375). All eight checks passed on both merges: Documentation baseline consistency, Frontend install/checks/static hosting, .NET 10 and PostgreSQL 18 least-privilege tests, Production HTTPS evidence export, Windows publish and PowerShell validation, Analyze (csharp), Analyze (javascript-typescript) and CodeQL.
- **Documentation-baseline drift closed at the source:** the nine canonical documents claimed PR #372 (`e1bbc3ca…`) as the live `main` after PR #373 had merged, because the validator only compared a branch with its own merge base. `scripts/validate-doc-baseline.py` now also supports `--require-current-main`, which fails when the documented baseline is behind the live `main` tip; CI runs it on the protected branch. The opening checkpoint of every canonical document moves to PR #373, and the PR #372 checkpoint is preserved in [the governing history archive](archive/GOVERNING-HISTORY.md) rather than deleted.
- **Legacy frontend facades removed (AUD-24 closed):** the 37-file compatibility surface (`features/`, root `components/`, `hooks/`, `layouts/`, `localization/`, `services/`, `shared/utils/csrf.ts` and the duplicate `utils/` adapters) is deleted. The planned-project dispatcher moved to its owning module (`modules/module-b-projects/components/PlannedProjectModuleView.tsx`). Two thin adapters remain because active code still imports them (`utils/moduleCatalog.ts` → `core/modules/registry.ts`, `utils/navigation.ts` → `app/routeRegistry.ts`), and `frontendArchitecture.test.ts` now fails if any retired facade path, or a nested `apps/local-web` package/Vite config, is re-introduced.
- **One frontend toolchain:** the nested `apps/local-web/package.json` and `apps/local-web/vite.config.ts` are deleted. They had no lockfile, declared versions that contradicted the root (`vite` 8.3 vs 8.4, `lucide-react` 0.546 vs 1.87, `@types/node` 22 vs 26) and made documented `npm --prefix apps/local-web ci` commands fail with `EUSAGE`. The root `package.json`, root `package-lock.json` and root `vite.config.ts` are now the only frontend toolchain, and the architecture test enforces it.
- **CSRF scope re-examined and kept strict (backend):** an attempt to narrow anti-forgery proof to "requests that carry an ambient cookie" was reverted before merge. `PostgresEndToEndTests` pins the contract — a cookie-less `POST /api/setup/initialize` must answer `403 CSRF_TOKEN_INVALID` — and it is the right contract: a cross-site form post to setup is CSRF-sensitive even when the victim holds no cookie, because the endpoint creates the administrator account, and the SPA fetches `/api/auth/csrf` before first-run setup (`core/api/csrf.ts`). Every state-changing `/api` request therefore still needs `X-CSRF-TOKEN`. See D-017.4.
- **First-run bootstrap guard left as shipped:** a null `RemoteIpAddress` is still treated as a local call in `Development` (the in-process test host leaves it unset). Tightening it was attempted and reverted: refusing null addresses made setup answer `403 CSRF_TOKEN_INVALID` in the integration host and cascaded into every suite that needs a set-up organization. Hardening this belongs with a real-host test, not a blind change.
- **Test-scope guard added:** `scripts/check-frontend-test-coverage.py` (with a self-test) fails when a `*.test.ts` file exists outside the directory the `npm test` glob executes, and CI runs it as `npm run check:test-scope`. This closes the silent part of AUD-12 without claiming coverage measurement.
- **Build and dependency policy tightened:** `global.json` pins the .NET 10 SDK band, and `TreatWarningsAsErrors` now covers the three test projects as well as the five source projects.
- **Freshness rule settled (third iteration, now with the workflow's real constraint):** "the documented baseline must be the live `main` tip" is unsatisfiable for the pull request that advances it, and with squash merges that pull request cannot know its own merge SHA either. The rule now accepts the tip, or the commit the tip was reviewed on (exactly one merge behind, cited with the merge's PR number), or the branch's own merge base. Deeper staleness is drift, which is what catches the original defect (PR #372 cited while `main` was two merges ahead). Both earlier versions were wrong in opposite directions: the first went red on every merge (PR #375 → #376 → #377), the second was green in review and red the instant it merged.
- **Freshness rule made merge-stable:** the first version of the freshness gate required the documented baseline to be the live `main` tip or the merge that produced it, so every documentation pull request went red the moment it merged — PR #375 had to be followed by PR #376 just to advance the claim, and that would never end. The rule now also accepts the documented baseline equalling the branch's own merge base (the state a branch describes while in review), and the `--require-current-main` arm runs only on `main` pushes, where the tip comparison is unambiguous. The three genuinely bad states are still caught: a claim that is behind the tip without being this branch's base, two documents that disagree, and a claim that cites a commit unrelated to `main`.
- **Documentation history consolidated (no content loss):** the 41 historical blocks that were duplicated across the nine canonical documents now live once in `docs/archive/GOVERNING-HISTORY.md` with a contents index; the canonical set drops from 17,218 to about 13,700 lines without deleting a single record. The PR #372 checkpoint, the D-016 record and all earlier operational checkpoints are preserved there byte-for-byte.
- **Source evidence given a permanent home (AUD-18):** the 171 tracked JORADP binaries (168 PNG pages, `A2026061.pdf`, `F2026061.pdf`, one bilingual workbook; 13,375,936 bytes) were moved byte-for-byte out of the temporary `.tmp-joradp/` name into `docs/reference-data/sources/`, and every SHA-256 is recorded in `docs/reference-data/SOURCE-IMAGE-INDEX.md`. Nothing was re-encoded or deleted: 92 files are cited by exact filename in a CSV, doc or script, 74 are cited through their source issue, and 5 are retained deliberately as the comparison side of open P1-35 findings. `scripts/check-source-image-index.py` (`npm run check:source-images`, 4/4 self-test, wired into CI) fails if a listed SHA-256 changes, a file gains no manifest row, or the retired `.tmp-joradp` name reappears.
- **npm-script integrity guard:** `scripts/check-npm-scripts.py` (3/3 self-test, `npm run check:npm-scripts`, wired into CI) fails when a `package.json` script names a path that does not exist. It exempts generated directories and `rm`/`rmdir` targets, because those are expected to be absent on a clean checkout — the first version missed that and went red in CI on `clean: rm -rf dist apps/local-web/dist` while passing locally. Deleting the duplicated Vite config had silently broken `npm run build:aspnetcore`; it now builds through the single root config, and the checker plus `.gitattributes` prevent a repeat.
- **Owner decision D-016 (11 December 2026) stands:** Phase 1 frozen (deferred, not completed), Phase 2 delivery authorized; the P2-03 qualified Algerian legal/notarial sign-off is a hard gate before any statutory rule is encoded; the 3 December 2026 no-AI-product-functionality decision stands; no production deployment or release is authorized.
- **Evidence boundary:** every statement above is a repository-local code, script, test or documentation change verified by the commands recorded in this PR. The .NET and PostgreSQL 18 suites could not be executed in the remediation environment (no .NET SDK); they remain authoritative only through the recorded CI job. No manual acceptance, institutional acceptance, legal sign-off, deployment or database operation is claimed.
- This checkpoint supersedes the PR #372 checkpoint, which now lives in [the governing history archive](archive/GOVERNING-HISTORY.md). Earlier checkpoints remain historical context there and are not the current repository baseline.
> The whole-repository checkpoints and decision records that this document used to repeat verbatim now live in a single append-only archive: [GOVERNING-HISTORY.md](archive/GOVERNING-HISTORY.md). Only the current checkpoint and this document's own subject matter stay here.

## Historical checkpoint — prior baseline snapshot (superseded 25 November 2026)

### Historical snapshot — Current security checkpoint — PR #247 merged (`94fda20`); evidence and runner files only — the refused-navigation behaviour and the D8 audit-record gap stay as recorded — 24 November 2026




- Current verified main SHA: `94fda20e51d871b526380bc388e864f077623078` (squash merge of PR #247 carrying the manual-browser evidence package and the lint-ratchet repair), resolved live on 24 November 2026; the branch carrying this checkpoint is the pull request under review on top of it.
- **Second pass on the round-2 ledger (PR #244, no new execution):** `W9-7` is fixed in code — every sidebar nav button now carries `aria-current="page"` when it is the active route, plus a 2 px light inline-start rule and a heavier weight, so the active item no longer depends on colour alone, and the inactive item keeps a transparent border so nothing shifts. `W5-3` is reclassified as a **preview-parity gap**: `ProjectCustomer.Create` already refuses a phone whose digits fall outside 7–15 (`CUSTOMER_PHONE_INVALID`, `src/PromoGest.Domain/Entities/ProjectCustomerEntities.cs`), and the SPA already localizes that code in AR/FR, while `dev-api-middleware.ts` performs no such check and therefore answered `201`; the preview cannot produce the refusal, so the row must not be scored from it. Both stay unverified in a browser.
- **A refused navigation is visible, still unaudited (D8):** `AppContentRouter` already refused a route `canAccessRoute` rejected and already rendered `getDeniedRouteNotice`, then navigated away in the same commit, so the refusal existed for a single frame — correctly reported by the round-2 run as a silent bounce to `/`. The refusal now stays on screen with an explicit «المساحة» / «Espace» action, and the AR/FR strings no longer claim a redirect. **No access-denial audit record is written for a refused SPA navigation**, on either side; that gap is unchanged and open. The server-side `ACCESS_DENIED` records of the preview remain server-side only, and the `PROJECT_NOT_COMMERCIALIZABLE` parity note still applies.
- Exact-main push [CI 45282162897](https://github.com/younestech31/PROMO-GEST/actions/runs/45282162897) passed 4/4 and [CodeQL 45282162988](https://github.com/younestech31/PROMO-GEST/actions/runs/45282162988) passed 2/2 on this SHA; PR head `5ca7483db5c117e0b677f5443ef81d93ce46dca5` passed CI 45281303388 4/4 and CodeQL 45281303420 2/2.
- **Review queue UI is not a privilege boundary (merged in PR #237):** the Module E reservations screen only renders the review action for users who already hold the project-scoped `sales.reservations.manage` write gate, and the POST still carries the optimistic concurrency stamp; hiding or showing the control never replaces the server-side authorization, project-scope, and state checks, and the action changes no status, unit, expiry, or project state.
- PR #235 added only two nullable review timestamps, one partial index, and one consistency constraint on `project_sales_reservations`; the review endpoint reuses the existing project-scoped write gate and writes an append-only `PROJECT_RESERVATION_REVIEW_COMPLETED` audit record. It changed no authentication, session, cookie, CSRF, authorization, rate-limit, or deployment behaviour. The added `Documentation baseline consistency` CI job runs with `contents: read`, reads documentation and the local git graph only, and holds no repository write permission.
- `REQ-A10` / `P1-19` remain `IMPLEMENTED_NOT_VERIFIED`: the sessions API is merged and automated-tested, but the account-security UI, the explicit IP/User-Agent privacy warning, and manual Arabic RTL / French LTR acceptance remain pending. IP/User-Agent stay device metadata, not proof of physical location or identity; token material must never reach UI or logs.
- `P1-17`, `P1-15`, `P1-36`, `P1-38`, `P1-11` remain `In Review / Pending`; `P1-09`/`P1-10` ordering, the `P1-01`/`P1-35` deferral, `P1-02`/`P1-34` blockers, and Phase 1 `IN_PROGRESS` are unchanged.
- `main.protected=false` remains as previously observed; the token used here received HTTP 403 on the branch-protection endpoint, so it is not re-verified by this change, and no protection or ruleset setting was altered.

---

- **Phase 1 acceptance round 2, security-relevant observations (24 November 2026, documentation only):** on the disposable Vite in-memory preview, a direct navigation to `/admin/users` by an employee without the management role **was blocked but left no access-denial audit event** (`W10-5`), and the user-management screen renders the System Administrator row without a deactivate control and with the label «مدير النظام» / «Administrateur Système» rather than the unique-administrator wording (`W2-7`), so `CANNOT_DEACTIVATE_SYSTEM_ADMIN` cannot be exercised from the UI. The audit log also renders severity and summary values in English inside the Arabic RTL view, producing bidi inversion (`W10-5`). These are recorded defects, not accepted behaviour; no permission, policy, CSRF or audit rule was changed by the round.
- **What the round does not prove:** every authorization claim still rests on the server-side tests and the PostgreSQL 18 integration suites, not on this preview. `P1-09` stays `In Review / Pending`; `REQ-A09` / `P1-17` and `REQ-A10` / `P1-19` stay `IMPLEMENTED_NOT_VERIFIED` and are blocked by missing SPA wiring, not by missing acceptance.

## Historical checkpoint — PR #234 merged; ADR-0018 suspension review marker implemented; ADR-0018 commercialization gate implemented on branch on exact main SHA (superseded by PR #235) — 23 November 2026




- Current verified main SHA: `3052125e54524ed047e31ed70f1d1ae50c501d92` (PR #234, documentation and verification scripts only; resolved live on 23 November 2026 with 0 open pull requests).
- Exact-main push [CI 45260908072](https://github.com/younestech31/PROMO-GEST/actions/runs/45260908072) passed 4/4 and [CodeQL 45260907054](https://github.com/younestech31/PROMO-GEST/actions/runs/45260907054) passed 2/2 on this SHA, including the C# and JavaScript/TypeScript analyses; PR head `7056075df9b018df798e94ae228449a5e9f72797` passed [CI 45260095700](https://github.com/younestech31/PROMO-GEST/actions/runs/45260095700) 4/4 and [CodeQL 45260095291](https://github.com/younestech31/PROMO-GEST/actions/runs/45260095291) 2/2.
- PR #234 changed no authentication, session, cookie, CSRF, authorization, rate-limit, audit, schema, or deployment behaviour. The added `Documentation baseline consistency` CI job runs with `contents: read`, reads documentation and the local git graph only, and holds no repository write permission.
- `REQ-A10` / `P1-19` remain `IMPLEMENTED_NOT_VERIFIED`: the sessions API is merged and automated-tested, but the account-security UI, the explicit IP/User-Agent privacy warning, and manual Arabic RTL / French LTR acceptance remain pending. IP/User-Agent stay device metadata, not proof of physical location or identity; token material must never reach UI or logs.
- `P1-17`, `P1-15`, `P1-36`, `P1-38`, `P1-11` remain `In Review / Pending`; `P1-09`/`P1-10` ordering, the `P1-01`/`P1-35` deferral, `P1-02`/`P1-34` blockers, and Phase 1 `IN_PROGRESS` are unchanged.
- `main.protected=false` remains as previously observed; the token used here received HTTP 403 on the branch-protection endpoint, so it is not re-verified by this change, and no protection or ruleset setting was altered.

---

## Historical checkpoint — PR #233 merged; ADR-0018 suspension review marker implemented; ADR-0018 commercialization gate implemented on branch on exact main SHA (superseded by PR #234) — 23 November 2026



- Current verified main SHA: `d82ce3111404ca09b65b890cc83333ae14c1207e` (PR #233, documentation and verification scripts only; resolved live on 23 November 2026 with 0 open pull requests).
- Exact-main push [CI 45239102202](https://github.com/younestech31/PROMO-GEST/actions/runs/45239102202) passed 4/4 and [CodeQL 45239102469](https://github.com/younestech31/PROMO-GEST/actions/runs/45239102469) passed 2/2 on this SHA, including the C# and JavaScript/TypeScript analyses; PR head `dbf6e5da8da5f0246a7771dd47da78dfb9d02879` passed [CI 45238305449](https://github.com/younestech31/PROMO-GEST/actions/runs/45238305449) 4/4 and [CodeQL 45238305575](https://github.com/younestech31/PROMO-GEST/actions/runs/45238305575) 2/2.
- PR #233 changed no authentication, session, cookie, CSRF, authorization, rate-limit, audit, schema, or deployment behaviour. The added `Documentation baseline consistency` CI job runs with `contents: read`, reads documentation and the local git graph only, and holds no repository write permission.
- `REQ-A10` / `P1-19` remain `IMPLEMENTED_NOT_VERIFIED`: the sessions API is merged and automated-tested, but the account-security UI, the explicit IP/User-Agent privacy warning, and manual Arabic RTL / French LTR acceptance remain pending. IP/User-Agent stay device metadata, not proof of physical location or identity; token material must never reach UI or logs.
- `P1-17`, `P1-15`, `P1-36`, `P1-38`, `P1-11` remain `In Review / Pending`; `P1-09`/`P1-10` ordering, the `P1-01`/`P1-35` deferral, `P1-02`/`P1-34` blockers, and Phase 1 `IN_PROGRESS` are unchanged.
- `main.protected=false` remains as previously observed; the token used here received HTTP 403 on the branch-protection endpoint, so it is not re-verified by this change, and no protection or ruleset setting was altered.

---

## Historical checkpoint — PR #232 merged; ADR-0018 commercialization gate implemented on branch on exact main SHA (superseded by PR #233) — 23 November 2026


- Current verified main SHA: `dcfcc9468e312c358bbf3b259663dcae542e3baf` (PR #232, documentation and verification scripts only; resolved live on 23 November 2026 with 0 open pull requests).
- Exact-main push [CI 45230230554](https://github.com/younestech31/PROMO-GEST/actions/runs/45230230554) passed 4/4 and [CodeQL 45230230992](https://github.com/younestech31/PROMO-GEST/actions/runs/45230230992) passed 2/2 on this SHA, including the C# and JavaScript/TypeScript analyses; PR head `00264c1745b070c6c9ac1561321590b3213f7c38` passed [CI 45229345952](https://github.com/younestech31/PROMO-GEST/actions/runs/45229345952) 4/4 and [CodeQL 45229345930](https://github.com/younestech31/PROMO-GEST/actions/runs/45229345930) 2/2.
- PR #232 changed no authentication, session, cookie, CSRF, authorization, rate-limit, audit, schema, or deployment behaviour. The added `Documentation baseline consistency` CI job runs with `contents: read`, reads documentation and the local git graph only, and holds no repository write permission.
- `REQ-A10` / `P1-19` remain `IMPLEMENTED_NOT_VERIFIED`: the sessions API is merged and automated-tested, but the account-security UI, the explicit IP/User-Agent privacy warning, and manual Arabic RTL / French LTR acceptance remain pending. IP/User-Agent stay device metadata, not proof of physical location or identity; token material must never reach UI or logs.
- `P1-17`, `P1-15`, `P1-36`, `P1-38`, `P1-11` remain `In Review / Pending`; `P1-09`/`P1-10` ordering, the `P1-01`/`P1-35` deferral, `P1-02`/`P1-34` blockers, and Phase 1 `IN_PROGRESS` are unchanged.
- `main.protected=false` remains as previously observed; the token used here received HTTP 403 on the branch-protection endpoint, so it is not re-verified by this change, and no protection or ruleset setting was altered.

---

## Historical checkpoint — PR #231 merged on exact main SHA (superseded by PR #232) — 23 November 2026


- Current verified main SHA: `71a973beb3ecabffd0652729a34d237f634d5f04` (PR #231, documentation and verification scripts only; resolved live on 23 November 2026 with 0 open pull requests).
- Exact-main push [CI 45227025283](https://github.com/younestech31/PROMO-GEST/actions/runs/45227025283) passed 3/3 and [CodeQL 45227025334](https://github.com/younestech31/PROMO-GEST/actions/runs/45227025334) passed 2/2 on this SHA, including the C# and JavaScript/TypeScript analyses; PR head `0509d47cca23acebbfe492ab659c48acce3d5479` passed [CI 45226138616](https://github.com/younestech31/PROMO-GEST/actions/runs/45226138616) 3/3 and [CodeQL 45226138537](https://github.com/younestech31/PROMO-GEST/actions/runs/45226138537) 2/2.
- PR #231 changed no authentication, session, cookie, CSRF, authorization, rate-limit, audit, schema, or deployment behaviour. The added `Documentation baseline consistency` CI job runs with `contents: read`, reads documentation and the local git graph only, and holds no repository write permission.
- `REQ-A10` / `P1-19` remain `IMPLEMENTED_NOT_VERIFIED`: the sessions API is merged and automated-tested, but the account-security UI, the explicit IP/User-Agent privacy warning, and manual Arabic RTL / French LTR acceptance remain pending. IP/User-Agent stay device metadata, not proof of physical location or identity; token material must never reach UI or logs.
- `P1-17`, `P1-15`, `P1-36`, `P1-38`, `P1-11` remain `In Review / Pending`; `P1-09`/`P1-10` ordering, the `P1-01`/`P1-35` deferral, `P1-02`/`P1-34` blockers, and Phase 1 `IN_PROGRESS` are unchanged.
- `main.protected=false` remains as previously observed; the token used here received HTTP 403 on the branch-protection endpoint, so it is not re-verified by this change, and no protection or ruleset setting was altered.

---

## Historical security checkpoint — PR #230 merged on exact main SHA (superseded by PR #231) — 23 November 2026

- Current verified main SHA: `690471236b1af36323e2e7ea89aa0cbc0e76a0c8` (PR #230, documentation only; resolved live on 23 November 2026 with 0 open pull requests; it records the last verified implementation merge, not this documentation synchronization's own merge commit).
- Exact-main push [CI 45216916775](https://github.com/younestech31/PROMO-GEST/actions/runs/45216916775) passed 3/3 and [CodeQL 45216916842](https://github.com/younestech31/PROMO-GEST/actions/runs/45216916842) passed 2/2 on this SHA, including the C# and JavaScript/TypeScript analyses. PR #230 changed documentation only: no authentication, session, cookie, CSRF, authorization, rate-limit, audit, schema, or deployment behaviour was modified.
- Correction: the previous checkpoint named `690a0c4e8235f93846c267fb4ab5b985b354bd21` (PR #228) as the live `main`; that header went stale when PR #230 merged at `690471236b1af36323e2e7ea89aa0cbc0e76a0c8`. The PR #228 security block below is historical provenance and its P1-19 control description remains accurate.
- `REQ-A10` / `P1-19` remain `IMPLEMENTED_NOT_VERIFIED`: the sessions API is merged and automated-tested, but the account-security UI, the explicit IP/User-Agent privacy warning, and manual Arabic RTL / French LTR acceptance remain pending. IP/User-Agent stay device metadata, not proof of physical location or identity; token material must never reach UI or logs.
- `P1-17`, `P1-15`, `P1-36`, `P1-38`, `P1-11` remain `In Review / Pending`; `P1-09`/`P1-10` ordering, the `P1-01`/`P1-35` deferral, `P1-02`/`P1-34` blockers, and Phase 1 `IN_PROGRESS` are unchanged.
- `main.protected=false` remains as previously observed; the token used here received HTTP 403 on the branch-protection endpoint, so it is not re-verified by this change, and no protection or ruleset setting was altered.

---

## Historical security checkpoint — PR #228 merged and verified on exact main SHA (superseded by PR #230) — 23 November 2026

- Current verified main SHA: `690a0c4e8235f93846c267fb4ab5b985b354bd21` (PR #228).
- PR-head CI [45205903191](https://github.com/younestech31/PROMO-GEST/actions/runs/45205903191) passed 3/3 and CodeQL [45205903184](https://github.com/younestech31/PROMO-GEST/actions/runs/45205903184) passed 2/2. Exact-main push CI [45207224823](https://github.com/younestech31/PROMO-GEST/actions/runs/45207224823) passed 3/3 and CodeQL [45207225005](https://github.com/younestech31/PROMO-GEST/actions/runs/45207225005) passed 2/2 on the same merge SHA.
- P1-19 adds owner-bound session inventory and selective revocation, CSRF-protected mutation, explicit current-session sign-out confirmation, no token/hash/SecurityStamp disclosure, session-row optimistic concurrency and atomic append-only audit. Additive migration `20261123151500_UserSessionConcurrencyStamp` backfills existing local `user_sessions` rows before enforcing `NOT NULL`.
- Exact-main tests: Domain 51/51, Application 24/24, PostgreSQL 18 Integration 50/50, Windows DPAPI 1/1; migration-owner/runtime checks and the full database/storage/Data Protection restore drill passed.
- **Security acceptance boundary:** REQ-A10 remains `IMPLEMENTED_NOT_VERIFIED` pending the account-security UI, an explicit IP/User-Agent privacy warning, and manual Arabic RTL / French LTR acceptance. IP/User-Agent are device metadata, not proof of physical location or identity. Do not expose token material in UI or logs.
- P1-17 remains `IMPLEMENTED_NOT_VERIFIED` pending language-selector UI; P1-15 remains `IMPLEMENTED_NOT_VERIFIED` pending manual bilingual UI acceptance. P1-09/P1-10 runtime dependency remains; no reservation implementation has been added. Municipality/legal approval and Phase 1 release boundaries remain unchanged.
- PR #227 corrected a disclosed accidental direct-main source-file write by removing that single file through a PR; no database operation occurred. Branch protection remains unchanged and `main.protected=false`.


---

## Verified repository snapshot — 22 November 2026 (audited before this documentation-only PR)

- **Audited source snapshot:** GitHub `main` was independently resolved at `5e361160cc29ce30947e3e7bea790f940a5c06a7` before this documentation-only synchronization. This SHA anchors the evidence below; it is not a promise that `main` remains at this SHA after this PR. Always resolve the live branch ref before starting work, merging, or reporting current repository state.
- **Product application/runtime baseline:** the last product application and aggregate-root runtime implementation remains PR #186 at `07cba896eec07bb28878d948a6cfb905313a2b22` (Project aggregate-root concurrency fix). PR #193 is a CI/packaging regression repair only; the 22 November P1-01 additions are evidence/validation artifacts and do not change the ASP.NET Core business runtime, React product behavior, EF schema, or production data.
- **Historical PR #188 evidence:** CI #44912565314 and CodeQL #44912565267 passed on historical snapshot `e6290cab7e784d7e83ef3c0108a2d74468ec3487`. Keep this as dated historical verification, not the live branch tip.
- **P1-01 supplement provenance:** commit `a7d1c549ae462e7ca9546606cd1ccd7bd62fcf77` was pushed directly to `main` at 2026-11-22 11:57:52 UTC. GitHub compare showed **15 changed paths**, not the 10 reported: the supplement, validator, tests and documentation were accompanied by an unintended root `package-lock.json` change and two backup-script mode changes. The Q110 supplement provides 102 new unique readings alongside 8 already covered rows (110/110 coverage); all remain pending practitioner decision. The post-1985 supplement has 38 records: 23 bilingual FR/AR PNG-verified, 4 Arabic-body PNG with existing French extraction, 3 partial-cache/body-gap cases, and 8 primary naming acts not located in cache. PNG hashes prove rendered image-byte identity, not PDF source identity or legal approval.
- **Original CI regression:** push CI [#45019855756](https://github.com/younestech31/PROMO-GEST/actions/runs/45019855756) failed at `npm ci` with EUSAGE because the rewritten lockfile did not match unchanged `package.json`. The same commit changed `scripts/check-backup-freshness.sh` and `scripts/test_check-backup-freshness.sh` from Git mode `100755` to `100644` while preserving file-content blobs. Original CodeQL [#45019855774](https://github.com/younestech31/PROMO-GEST/actions/runs/45019855774) passed both language analyses; that did not compensate for failed CI.
- **Bounded repair:** PR [#193](https://github.com/younestech31/PROMO-GEST/pull/193) restored the previously synchronized root lockfile and restored both backup scripts to mode `100755`, with unchanged script contents. Exactly three paths changed; no product runtime, tests, migrations, DB schema, business data, authorization, or security-policy changes were part of this repair. It merged at audited source snapshot `5e361160cc29ce30947e3e7bea790f940a5c06a7`.
- **PR-head verification:** CI [#45020548509](https://github.com/younestech31/PROMO-GEST/actions/runs/45020548509) passed all three jobs (Frontend, .NET 10/PostgreSQL 18, Windows); CodeQL [#45020548471](https://github.com/younestech31/PROMO-GEST/actions/runs/45020548471) passed C# and JavaScript/TypeScript.
- **Post-merge verification on the exact audited SHA:** main CI [#45020871059](https://github.com/younestech31/PROMO-GEST/actions/runs/45020871059) passed all three jobs. Frontend dependency install, security/territorial validators, strict TypeScript, lint, tests, build and static hosting passed; .NET 10/PostgreSQL 18 solution build, domain/application tests, migration and least-privilege integration checks, and database/storage/Data Protection restore drill passed; Windows publish and PowerShell/backup checks passed. CodeQL [#45020871024](https://github.com/younestech31/PROMO-GEST/actions/runs/45020871024) passed both C# and JavaScript/TypeScript analyses on the same SHA.
- **Branch-tip rule:** after this docs-only PR merges, the live `main` SHA will change again. Do not call this audited SHA the current tip after merge; resolve `main` directly every session.
- **P1-15 acceptance boundary:** the aggregate-root concurrency implementation and deterministic PostgreSQL 18 coverage are merged, but keep the capability `IMPLEMENTED_NOT_VERIFIED` and task In Review / Pending until actual manual Arabic RTL / French LTR acceptance is evidenced. Automated checks do not replace practitioner/operator acceptance.
- **P1-01 remains the Phase 1 gate:** P1-01 stays In Progress / Pending; all 1,541 master-ledger practitioner sign-offs remain PENDING. `W30-R007` remains NEEDS_EVIDENCE (proposed code `3021`; `valid_from` and reviewer decision remain blank). Eight primary naming acts remain uncached, three source-body image items remain incomplete, and Arabic review of Decrees 92-412 and 06-256 remains outstanding. No commune records are imported (`communesCount = 0`); P1-02 remains Blocked. Q110 visual coverage and CI validators do not constitute legal acceptance. No Phase 2–5 advancement is authorized.
- **Repository governance risk:** GitHub reports `main` branch protection disabled and required status-check enforcement off. This was observed and recorded, not changed by these tasks. Do not interpret green manually inspected checks as branch-level enforcement.
- **Production/data boundary:** no production database, local customer data, Cloud SQL business data, commune imports, credentials, roles, permissions, authorization policy, CSRF, immutable audit, deployment configuration, or branch protection settings were changed by this documentation synchronization or PR #193.

---

## P1-15 — Concurrent last-ProjectManager invariant (PR #186)

- PR #186 merged at `07cba896eec07bb28878d948a6cfb905313a2b22`. Existing-member role/capability updates touch the Project aggregate root, rotating the Project concurrency token in the same SaveChanges transaction as the membership and audit event.
- Competing demotions/removals against different membership rows cannot both commit against the same root version; the losing transaction returns HTTP 409 `CONCURRENCY_CONFLICT` and rolls back its pending membership and audit changes.
- The real PostgreSQL 18 deterministic-barrier integration test passed on the exact PR head; CI/CodeQL evidence and the post-merge verification limitation are recorded in CURRENT-STATE-BASELINE.md.
- No permission, role, SYSTEM_ADMIN, CSRF, audit, or authorization policy was loosened. P1-15 remains `IMPLEMENTED_NOT_VERIFIED` until post-merge checks and manual bilingual acceptance are evidenced.

---

# PROMO GEST — Security Architecture & Authorization Matrix

**Verified Against:** `src/PromoGest.Infrastructure/Security/SecurityServices.cs`, `src/PromoGest.Infrastructure/Persistence/DbInitializer.cs`, `src/PromoGest.Domain/Entities/RbacEntities.cs`, `src/PromoGest.Api/Middleware/ApiMiddleware.cs`, `src/PromoGest.Api/Security/SessionAuthenticationHandler.cs`, `src/PromoGest.Api/Controllers/AuthController.cs`, and `src/PromoGest.Application/Services/*.cs`.

---

## 1. Security-by-Design Foundation

| Control | Concrete Implementation | Verified Source |
|---|---|---|
| **Single System Administrator** | Enforced in Domain, `SetupService`, `UserManagementService`, and PostgreSQL partial unique index `ux_users_single_system_admin` (`WHERE is_system_administrator = true`). | `User.cs`, `UserConfiguration.cs`, `Application.Tests` |
| **Setup Bootstrap Guard & Denial Audit** | `POST /api/setup/initialize` allows execution only from loopback client IPs (`_environment.IsDevelopment()` when `RemoteIpAddress` is null) or with a constant-time verified `X-PROMOGEST-SETUP-TOKEN` (`Security:SetupBootstrapToken` / `PROMOGEST_SETUP_TOKEN`). Each denial reaching the guard persists `SETUP_BOOTSTRAP_DENIED` with an anonymous actor, source IP and User-Agent only; it never stores the supplied token or request body. The audit write has a bounded five-second attempt; failure leaves the request forbidden and is logged for operators. `GET /api/setup/status` omits `initializedAtUtc` and reports `requiresBootstrapToken`. | `SetupController.cs`, `SetupService.cs`, `PostgresEndToEndTests.cs` |
| **Setup Bootstrap Rate Limit** | Anonymous `POST /api/setup/initialize` is limited to 5 requests per client IP per minute by default (configurable via `Security:SetupRateLimitPermitLimit`, bounded 1–60); excess requests receive HTTP 429 before initialization runs. | `Program.cs`, `SetupController.cs`, `PostgresEndToEndTests.cs` |
| **Password Policy, Hashing & Lockout** | `PasswordPolicyValidator` enforces length `10..128` (`MaximumLength = 128`); `AuthService.LoginAsync` rejects passwords `> 128` chars before hashing to prevent CPU DoS. **`Pbkdf2PasswordHasher` (`PBKDF2-SHA512`, 310,000 iterations, random 16-byte salt, 32-byte hash, serialized format `PBKDF2-SHA512$<iterations>$<salt_b64>$<hash_b64>`)**; 5 consecutive failed logins trigger a 15-minute lockout (`FailedLoginAttempts`, `LockoutEndUtc`), and stale counters reset after lockout expiry so a user always gets 5 fresh attempts after expiry. Newly created or administratively reset employees must change their temporary password within a configurable deadline (`Security:TemporaryPasswordLifetimeHours`, 1–168 hours, default 24) before business APIs are available. The forced rotation shipped with PR #161 and is `IMPLEMENTED_NOT_VERIFIED` for manual Arabic/French review. | `PasswordPolicyValidator.cs`, `User.cs`, `UserManagementService.cs`, `AuthService.cs`, `PasswordChangeRequiredMiddleware`, `PostgresEndToEndTests.cs` |
| **Zero Credential Enumeration** | Unknown username, wrong password, inactive user, and locked account all return a uniform `AUTH_INVALID_CREDENTIALS` error. | `AuthService.cs`, `Application.Tests` |
| **Opaque HTTP-Only Sessions** | 256-bit random session token (`CryptoSessionTokenGenerator`) stored only as SHA-256 hex in `user_sessions`; issued as **`__Host-promogest_session`** in Production and all HTTPS contexts (`HttpOnly`, `Secure`, `Path=/`, no `Domain`). Plain-HTTP Development alone retains the legacy `promogest_session` name. HTTPS Development preview keeps `SameSite=None; Secure; Partitioned`; local HTTP keeps its prior behavior. Secure-context login retires any presented legacy session and clears the old cookie; logout revokes both a current host-prefixed and any presented legacy token. No bearer tokens in `localStorage`. | `SecurityServices.cs`, `SessionAuthenticationHandler.cs`, `AuthController.cs`, `DevelopmentPreviewCookiePolicy.cs`, `PostgresEndToEndTests.cs` |
| **CSRF Protection** | `CsrfValidationMiddleware` enforces Antiforgery validation matching `.PromoGest.Antiforgery` cookie against `X-CSRF-TOKEN` header on **every** state-changing `/api/*` request (`POST`, `PUT`, `PATCH`, `DELETE`, including login and first-run setup after fetching the intentionally `[AllowAnonymous]` bootstrap endpoint `GET /api/auth/csrf`). | `ApiMiddleware.cs`, `AuthController.cs`, `SessionAuthenticationHandler.cs` |
| **Security Headers & CSP** | `SecurityHeadersMiddleware` sets `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer`, `Permissions-Policy`, and CSP including `object-src 'none'`, `frame-ancestors 'none'`, and same-origin defaults. Production responses receive HSTS only after forwarded scheme processing; Development/preview does not cache HSTS. | `ApiMiddleware.cs`, `Program.cs`, `HttpSecurityDefaults.cs`, `SecurityHeadersMiddlewareTests.cs`, `PostgresEndToEndTests.cs` |
| **Sensitive Response Cache & Health Exposure Policy** | Every `/api` and `/health` response receives `Cache-Control: no-store` centrally, including success, error/fallback, and CSRF-rejection responses. `/health/live` and `/health/ready` suppress `environmentMode` (`null`) outside `Development`. Static SPA routes and assets are excluded and retain their existing cache behavior. | `SecurityHeadersMiddleware`, `HealthChecks`, `SecurityHeadersMiddlewareTests.cs`, `PostgresEndToEndTests.cs` |
| **Development Preview Cookie Guard** | `DevelopmentPreviewCookiePolicy` activates **only** when `IsDevelopment()` AND request arrives from an HTTPS preview proxy (`*.run.app` or forwarded `https://`), emitting `SameSite=None; Secure; Partitioned`; Production & localhost HTTP remain untouched (`SameSite=Strict`). | `DevelopmentPreviewCookiePolicy.cs`, `Program.cs` |
| **Immutable Security Audit Log** | `audit_logs` protected by PostgreSQL `BEFORE UPDATE OR DELETE` trigger (`prevent_audit_log_mutation`) and runtime-role ACL. Business-operation audit write failures propagate and abort the operation; setup-denial auditing is best-effort with a five-second bound and preserves HTTP 403 if persistence fails. | `Migration #2`, `Application.Tests`, `SetupService.cs`, `SetupController.cs` |

### 1.1 Session & Credential Lifecycle (implemented 2026-11-20)

| Rule | Implementation | Configuration |
|---|---|---|
| **Absolute session lifetime** | `UserSession.ExpiresAtUtc` is set from the configured absolute lifetime at login and is also the cookie expiry. | `Security:SessionAbsoluteLifetimeHours` (1–72, default 12) |
| **Idle lock** | Every validated request compares `LastSeenAtUtc` with the idle timeout. An idle session is revoked individually and audited as `AUTH_SESSION_IDLE_EXPIRED`; the cookie is rejected on the next request. | `Security:SessionIdleTimeoutMinutes` (5–480, default 30) |
| **Activity touch** | `LastSeenAtUtc` is rewritten at most once per touch interval, bounding session writes per active user. | `Security:SessionTouchIntervalMinutes` (1–30, default 1) |
| **Temporary-password deadline** | Administrator-issued passwords carry `PasswordChangeRequiredUntilUtc`; login and session validation fail closed after it, and sessions are revoked with `AUTH_TEMPORARY_PASSWORD_EXPIRED`. | `Security:TemporaryPasswordLifetimeHours` (1–168, default 24) |
| **Voluntary rotation** | Any authenticated user may call `POST /api/auth/change-password` after proving the current password. Policy, reuse check, lockout accounting, `SecurityStamp` rotation and full session revocation apply exactly as in the forced path; the forced path additionally enforces the deadline. | — |
| **Self-service language preference (PR #225)** | Authenticated `PUT /api/auth/preferred-language` derives the target user exclusively from the session principal (no target ID); accepts only `ar` or `fr`; requires the caller's current `User.ConcurrencyStamp`; rotates the token on change; appends `USER_PREFERRED_LANGUAGE_UPDATED` in the same SaveChanges transaction; returns a refreshed session. Existing CSRF middleware, EF user-row concurrency token and temporary-password restriction remain in force. It does not modify `OrganizationSettings.DefaultLanguage`. | `User.cs`, `AuthContracts.cs`, `AuthService.cs`, `AuthController.cs`, `PreferredLanguageTests.cs`; merged in [PR #225](https://github.com/younestech31/PROMO-GEST/pull/225) at `3cc1b2ad6a23cd1456c2383fc2dab7fd274e7fec`; exact-main CI [45194420670](https://github.com/younestech31/PROMO-GEST/actions/runs/45194420670) and CodeQL [45194420798](https://github.com/younestech31/PROMO-GEST/actions/runs/45194420798) passed. |
| **Self-service session inventory and selective revocation (P1-19)** | Authenticated `GET /api/auth/sessions` derives the owner from the current principal and current opaque cookie; returns only active sessions belonging to that user, with creation/last-use/expiry/IP/User-Agent and a current-session marker. It never returns token material, token hash, or SecurityStamp. Authenticated `POST /api/auth/sessions/{sessionId}/revoke` uses an owner-bound `user_id + session_id` query; foreign, expired, and revoked IDs all return the same 404. Current-session revocation requires explicit `EndCurrentSession=true`, then clears the correct cookie. Session-row EF concurrency token ensures a race produces one successful revocation/audit and a 409 loser. Every state-changing call retains CSRF. Revoke-all remains unchanged for account deactivation/reset. | `UserSession`, `AuthService`, `AuthController`, `IUserRepository`, `EfUserRepository`, `SessionManagementTests.cs`, migration `20261123151500_UserSessionConcurrencyStamp`; merged in [PR #228](https://github.com/younestech31/PROMO-GEST/pull/228) at `690a0c4e8235f93846c267fb4ab5b985b354bd21`; PR/main CI and CodeQL passed (Domain 51/51, Application 24/24, PG18 Integration 50/50). UI/IP-UA privacy warning and manual bilingual acceptance remain pending Google AI Studio. |
| **Console recovery** | `--reset-admin-password` rotates the stamp, clears lockout and does not impose a hidden deadline; the operator is told to rotate the password after signing in. | — |
| **Consistency guard** | The composed policy fails at startup if the touch interval is not shorter than the idle timeout, or the idle timeout exceeds the absolute lifetime. | `DependencyInjection.AddPromoGestInfrastructure` |



**P1-19 truth boundary (23 November 2026):** PR #228 is merged on exact main SHA `690a0c4e8235f93846c267fb4ab5b985b354bd21`. PR-head CI [45205903191](https://github.com/younestech31/PROMO-GEST/actions/runs/45205903191) passed 3/3 and CodeQL [45205903184](https://github.com/younestech31/PROMO-GEST/actions/runs/45205903184) passed 2/2; exact-main push CI [45207224823](https://github.com/younestech31/PROMO-GEST/actions/runs/45207224823) passed 3/3 and CodeQL [45207225005](https://github.com/younestech31/PROMO-GEST/actions/runs/45207225005) passed 2/2. Domain 51/51, Application 24/24 and PostgreSQL 18 Integration 50/50 passed; migration-owner/runtime checks, existing-session migration backfill and full restore drill passed. The backend is merged and automated-verified, but the overall capability remains `IMPLEMENTED_NOT_VERIFIED`: sessions UI, explicit IP/User-Agent privacy warning, and manual Arabic RTL / French LTR acceptance are pending Google AI Studio. Notion task remains `In Review / Pending`; do not mark Done before evidence is attached. IP/User-Agent are informational device metadata, not proof of physical location or identity.

**P1-17 truth boundary (23 November 2026):** backend/domain/API and PostgreSQL 18 coverage are merged on `main` at `3cc1b2ad6a23cd1456c2383fc2dab7fd274e7fec` in PR #225. Exact-main push CI [45194420670](https://github.com/younestech31/PROMO-GEST/actions/runs/45194420670) passed all three jobs and CodeQL [45194420798](https://github.com/younestech31/PROMO-GEST/actions/runs/45194420798) passed both analyses on the same SHA. This establishes backend automated verification only, not end-user acceptance. The SPA selector must await API success, handle 409/network/server errors, restore the stored language from `SessionResponse`, and undergo manual Arabic RTL/French LTR acceptance; UI work remains delegated to Google AI Studio.

**Verification state:** PR-head CI 3/3 and CodeQL 2/2 passed; exact merge-SHA push CI 3/3 and CodeQL 2/2 passed. Capability remains `IMPLEMENTED_NOT_VERIFIED` until separately delegated SPA interaction and manual bilingual acceptance are evidenced.

**Frontend surface:** the authenticated sidebar exposes "change password" for every role, backed by a modal that reuses the shared password-strength validator and the central translation bundle. The forced-rotation screen uses the same bundle instead of inline bilingual strings.

---

## 2. Exact Seeded Role Catalog (7 Roles in `Role.cs` & `DbInitializer.cs`)

| Role Code | Arabic Name (`NameAr`) | French Name (`NameFr`) | `IsSystemRole` |
|---|---|---|---|
| `SYSTEM_ADMIN` | مدير النظام | Administrateur Système | `true` *(singleton account)* |
| `PROJECT_DIRECTOR` | مدير المشاريع | Directeur de Projets | `false` |
| `COMMERCIAL_MANAGER` | مسؤول المبيعات والتسويق | Responsable Commercial | `false` |
| `FINANCE_OFFICER` | مسؤول المالية والمحاسبة | Responsable Financier | `false` |
| `SITE_ENGINEER` | مهندس متابعة الأشغال | Ingénieur Travaux | `false` |
| `LEGAL_OFFICER` | المكلف بالشؤون القانونية والعقود | Chargé Juridique & Contrats | `false` |
| `VIEWER` | مستخدم للمطالعة فقط | Consultant Lecture Seule | `false` |

---

## 3. 18 Seeded Permissions: Seed Matrix vs Actual Enforcement Status

> **Governance Rule:** Seeding a permission in `DbInitializer.cs` does **not** prove an API service or UI checks it. The two tables below keep seeded grants and actual runtime checks strictly separated.

### 3.1 Seeded Role × Permission Grants (`DbInitializer.cs`)

| Permission Code | Module | `SYSTEM_ADMIN` | `PROJECT_DIRECTOR` | `COMMERCIAL_MANAGER` | `FINANCE_OFFICER` | `SITE_ENGINEER` | `LEGAL_OFFICER` | `VIEWER` |
|---|---|---|---|---|---|---|---|---|
| `org.read` | Organization | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| `org.manage` | Organization | ✓ | — | — | — | — | — | — |
| `users.read` | Administration | ✓ | — | — | — | — | — | — |
| `users.manage` | Administration | ✓ | — | — | — | — | — | — |
| `audit.read` | Security | ✓ | — | — | — | — | — | — |
| `projects.read` | Projects | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| `projects.create` | Projects | ✓ | ✓ | — | — | — | — | — |
| `projects.manage` | Projects | ✓ | ✓ | — | — | — | — | — |
| `projects.access.manage` | Projects | ✓ | ✓ | — | — | — | — | — |
| `projects.structure.manage` | Project Structure | ✓ | ✓ | — | — | ✓ | — | — |
| `files.read` | Documents | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | — |
| `files.write` | Documents | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | — |
| `customers.read` | Customers | ✓ | ✓ | ✓ | — | — | ✓ | — |
| `customers.manage` | Customers | ✓ | ✓ | ✓ | — | — | — | — |
| `sales.reservations.read` | Sales | ✓ | ✓ | ✓ | — | — | — | — |
| `sales.reservations.manage` | Sales | ✓ | ✓ | ✓ | — | — | — | — |
| `parties.directory.read` | Master Data | ✓ | ✓ | ✓ | — | — | — | — |
| `parties.identity.manage` | Master Data | ✓ | — | — | — | — | — | — |

### 3.2 Permission Enforcement Classification (Seeded vs Backend vs Preview vs Planned)

| Permission Code | Seeded? | Checked by API / Application (`src/`) | Available in Preview (`dev-api-middleware.ts`) | Frontend Helper (`permissions.ts`) | Effective Classification |
|---|---|---|---|---|---|
| `org.read` | Yes (all 7 roles) | **Checked** in `AuthService.BuildSessionResponse` (gates fiscal/contact organization summary fields alongside `org.manage` / `IsSystemAdministrator`) | Seeded in `ROLE_PERMS` | `OrganizationProfileView.tsx` checks `org.read` / `org.manage` | **Checked by API + Available in preview** |
| `org.manage` | Yes (`SYSTEM_ADMIN`) | **Checked** in `OrganizationProfileService.UpdateAsync` (`PUT /api/organization`, writes `ACCESS_DENIED` on failure) and `AuthService.BuildSessionResponse` (gates `ConcurrencyStamp`) | Seeded in `ROLE_PERMS` | `canManageOrganizationProfile` (`permissionPolicy.ts`, consumed by `App.tsx` and `OrganizationProfileView.tsx`) | **Checked by API + UI** |
| `users.read` | Yes (`SYSTEM_ADMIN`) | **Not checked separately** (`UserManagementService` checks `users.manage` for `ListUsers` and `ListRoles`) | Seeded in `ROLE_PERMS` | None (`canManageUsers` checks `users.manage`) | **Seeded only / Superseded by `users.manage` in API** |
| `users.manage` | Yes (`SYSTEM_ADMIN`) | **Checked** in `UserManagementService.EnsureCanManageUsersAsync` | Yes (seeded & enforced) | `canManageUsers` + `canAccessRoute` (`/admin/users`) | **Checked by API + Available in preview + Route Guarded** |
| `audit.read` | Yes (`SYSTEM_ADMIN`) | **Checked** in `AuditQueryService.ListRecentAsync` | Yes (seeded & enforced) | `canViewAuditLogs` + `canAccessRoute` (`/admin/audit`) | **Checked by API + Available in preview + Route Guarded** |
| `projects.read` | Yes (all 7 roles) | **Checked** in `ProjectStructureService`; `ProjectService` enforces explicit `ProjectMember` row (`ListForUserWithMembersAsync` / `GetMemberAsync`) | Seeded in `ROLE_PERMS` | Membership checked + `revokeProjectAccessFromState` | **Partially checked by API** (Structure checks it; `ProjectService` relies on `ProjectMember`) |
| `projects.create` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`) | **Checked** in `ProjectService.CreateProjectAsync` | Yes (seeded & enforced) | `canCreateProject` | **Checked by API + Available in preview** |
| `projects.manage` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`) | **Checked** in `ProjectService.UpdateProjectAsync` (+ `ProjectManager`) | Yes (seeded & enforced) | `canManageProjects` | **Checked by API + Available in preview** |
| `projects.access.manage` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`) | **Checked** in `ProjectService.EnsureCanManageProjectAccessAsync` (+ `ProjectManager`) | Yes (seeded & enforced) | `canManageProjectAccess` | **Checked by API + Available in preview** |
| `projects.structure.manage` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`, `SITE_ENGINEER`) | **Checked** in `ProjectStructureService` (+ `ProjectMember.CanManageConstruction \|\| ProjectManager`) | Yes (seeded & enforced in `devPreviewProjectStore.ts`) | `canManageProjectStructure` | **Checked by API + Available in preview + UI** |
| `files.read` | Yes (all roles except `VIEWER`) | **Checked** in `ProjectDocumentService` (`ListAsync`, `GetDownloadAsync`, plus category scoping and `customers.read` isolation for customer identity files) & `ProjectCustomerService` (`ValidateIdentityDocumentAsync`, DTO visibility) | Seeded & enforced in `dev-api-middleware.ts` (`/documents`, KYC metadata redaction, category scoping) | `canReadProjectDocuments` | **Checked by API + Preview parity** |
| `files.write` | Yes (all except `VIEWER`) | **Checked** in `ProjectDocumentService.UploadAsync` (+ `CanManageDocuments` + category scoping) | Seeded & enforced in `dev-api-middleware.ts` (`POST /documents` multipart upload + SHA-256 + category checks) | `canUploadProjectDocuments` | **Checked by API + Preview parity** |
| `customers.read` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`, `COMMERCIAL_MANAGER`, `LEGAL_OFFICER`) | **Checked** in `ProjectCustomerService`, `ProjectSalesReservationService`, and `ProjectDocumentService` (customer identity document isolation) | Seeded & enforced in `dev-api-middleware.ts` (including KYC identity file exclusion without `customers.read`) | `canReadProjectCustomers` | **Checked by API + Preview parity** |
| `customers.manage` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`, `COMMERCIAL_MANAGER`) | **Checked** in `ProjectCustomerService` (`CreateAsync`, `UpdateAsync`, `AddInteractionAsync`) | Seeded & enforced in `dev-api-middleware.ts` (+ `canManageSales`/`ProjectManager`, dual concurrency) | `canManageProjectCustomers` | **Checked by API + Preview parity** |
| `sales.reservations.read` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`, `COMMERCIAL_MANAGER`) | **Checked** in `ProjectSalesReservationService` (requires `customers.read` as well) | Seeded & enforced in `dev-api-middleware.ts` (requires `customers.read`) | `canReadProjectSalesReservations` | **Checked by API + Preview parity** |
| `sales.reservations.manage` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`, `COMMERCIAL_MANAGER`) | **Checked** in `ProjectSalesReservationService` (`CreateAsync`, `CancelAsync`) | Seeded & enforced in `dev-api-middleware.ts` (+ `canManageSales`/`ProjectManager`, expiry/cancel checks) | `canManageProjectSalesReservations` | **Checked by API + Preview parity** |
| `parties.directory.read` | Yes (`SYSTEM_ADMIN`, `PROJECT_DIRECTOR`, `COMMERCIAL_MANAGER`) | **Checked** in `PartyDirectoryService.SearchAsync` & `ProjectCustomerService.CreateAsync` (`PartyId` reuse) | Seeded & enforced in `dev-api-middleware.ts` (`GET /api/parties` + audit) | `canReadPartyDirectory` + `canAccessRoute` (`/organization/parties`) | **Checked by API + Preview parity + Route Guarded** |
| `parties.identity.manage` | Yes (`SYSTEM_ADMIN` only) | **Checked** in `PartyDirectoryService.UpdateIdentityAsync` & `ProjectCustomerService.UpdateAsync` | Seeded & enforced in `dev-api-middleware.ts` (`PUT /api/parties/:id`, `PUT /customers/:id` identity change, CAS) | `canManagePartyIdentity` | **Checked by API + Preview parity** *(no business role assigned yet)* |

---

## 4. Two-Layer Project Resource Scope (ADR-0006)

For all non-`SYSTEM_ADMIN` users, holding an organization role permission is **necessary but never sufficient** to access or mutate project-owned records:

```text
  Authorized Access = Active Authenticated Session
                    ∩ Global Role Permission (where checked)
                    ∩ Explicit ProjectMember Row (for target ProjectId)
                    ∩ Required ProjectMember Role / Capability Flag
```

| Project Operation | Required Global Permission | Required `ProjectMember` Condition (non-Admin) |
|---|---|---|
| Read Project Summary (non-financial fields) | *(Enforced by member filter/lookup)* | Any `ProjectMember` row; `EstimatedBudgetDzd` is separately gated by `CanViewFinancials` below |
| Read Estimated Project Budget | Existing project-read scope | Explicit `ProjectMember` row with `CanViewFinancials == true`; no implicit `SYSTEM_ADMIN` or `ProjectManager` bypass |
| Update Estimated Project Budget | `projects.manage` | Both `RoleInProject == ProjectManager` and `CanViewFinancials == true` on the actor's explicit membership |
| Read Project Structure | `projects.read` | Any `ProjectMember` row |
| Create Project | `projects.create` | Non-admin creator is explicitly assigned as `ProjectManager` with existing creation-time capabilities; `SYSTEM_ADMIN` creates with zero budget until a financial member is explicitly assigned |
| Update Project Details (non-financial master data) | `projects.manage` | `RoleInProject == ProjectManager`; send `EstimatedBudgetDzd: null` to preserve the restricted value when lacking `CanViewFinancials` |
| Manage Project Team | `projects.access.manage` | `RoleInProject == ProjectManager`; aggregate-root concurrency serializes role changes/removals so concurrent requests cannot remove or demote the last Project Manager |
| Manage Buildings / Floors / Units | `projects.structure.manage` | `CanManageConstruction == true \|\| RoleInProject == ProjectManager` |
| Read Project Documents | `files.read` *(plus `customers.read` for customer identity documents)* | Project membership + explicit category policy for all members, including ProjectManagers: `Financial` -> `CanViewFinancials`; `Permits` -> `CanManageConstruction || CanManageDocuments`; `Correspondence`/`Other` -> `CanManageDocuments`; `Commercial` -> `CanManageSales`; `Engineering`/`Plans` -> `CanManageConstruction || CanManageDocuments`; `Legal`/`LandAndTitle` -> `CanManageDocuments`. `SYSTEM_ADMIN` bypasses category checks. Customer identity documents additionally require `customers.read`. |
| Upload Project Documents | `files.read` + `files.write` | `CanManageDocuments == true` remains mandatory, plus the existing category upload policy (`Financial` -> `CanViewFinancials`, `Commercial` -> `CanManageSales`, `Engineering`/`Plans` -> `CanManageConstruction`; ProjectManager retains the existing category bypass). The P1-08 read matrix grants no upload/edit/archive/delete rights. |
| Read Customers & Interactions | `customers.read` | Any `ProjectMember` row |
| Create / Update Customers & Interactions | `customers.manage` + `customers.read` | `CanManageSales == true \|\| RoleInProject == ProjectManager` |
| Read Sales Reservations | `sales.reservations.read` + `customers.read` | Any `ProjectMember` row |
| Create / Cancel Reservations | `sales.reservations.manage` + `sales.reservations.read` + `customers.read` | `CanManageSales == true \|\| RoleInProject == ProjectManager` |
| Review Suspended-Project Holds | `sales.reservations.manage` + `sales.reservations.read` + `customers.read` (same write gate as cancellation) | `CanManageSales == true \|\| RoleInProject == ProjectManager` |

### 4.1 Last Project Manager invariant under concurrent membership changes

Every change to an existing `ProjectMember` role or capability flags, as well as membership removal, touches the owning `Project` aggregate root. EF Core persists that root's `ConcurrencyStamp` as a concurrency token in the same SaveChanges transaction as the child membership and its audit event. Concurrent requests that loaded the same project version therefore cannot both commit mutations to different manager rows: one succeeds and the other receives HTTP 409 `CONCURRENCY_CONFLICT`; the losing transaction rolls back its membership mutation and pending audit event. The service-level last-manager count remains an early, readable guard, but is not the concurrency control. PostgreSQL 18 integration tests use a deterministic SaveChanges barrier to exercise simultaneous demotions and simultaneous removals against independent request scopes.

---

## 5. Segregation of Duties (SoD) & PII Isolation Boundaries

1. **System Administrator vs Business Operations:** `SYSTEM_ADMIN` manages technical setup, employees/roles, audit logs, and emergency access—never an implicit financial approver. It has no automatic access to `EstimatedBudgetDzd`; a `ProjectMember` row with `CanViewFinancials == true` is required even for `SYSTEM_ADMIN` (`ADR-0011`). Projects created by `SYSTEM_ADMIN` deliberately have no default business `ProjectManager` until explicitly assigned (`ADR-0006`).
2. **Party Search vs Project Confidential Data (`ADR-0009`):** `parties.directory.read` permits searching organization-wide canonical `Party` identities (`Id`, `Kind`, `DisplayName`, `ConcurrencyStamp`) when adding customers, **without** granting access to project-specific phones, emails, addresses, notes/interactions, identity documents, or reservations in projects where the user is not a member.
3. **Identity Document & Category Isolation:** Even within a project, viewing or downloading a file linked as `ProjectCustomer.IdentityDocumentStoredFileId` requires `customers.read` (in addition to `files.read`), preventing non-commercial/non-legal members (e.g., site engineers) from accessing buyer KYC identity files via `/api/projects/{id}/documents`; sales users without `files.read` can still update non-document contact fields without unlinking the file. Category scoping further isolates `Financial`, `Commercial`, `Engineering`/`Plans`, and `Legal`/`LandAndTitle` documents by `ProjectMember` capabilities.
4. **Audit Accountability & Verified Party Directory Denials:**
   - User, project, structure, document, customer, reservation, and Party directory authorization denials are written as `ACCESS_DENIED` security audit events before the operation is rejected.
   - Returning a non-null project estimated budget on list/detail reads writes `PROJECT_FINANCIALS_VIEWED`; denied budget updates write `ACCESS_DENIED`. Successful project create/update events remain `PROJECT_CREATED` / `PROJECT_UPDATED`.
   - **Resolved — PR #36:** `PartyDirectoryService.EnsurePermissionAsync` writes the denial audit through `IAuditWriter` before throwing `ForbiddenDomainException`. `UpdateIdentityAsync` captures `previousKind` before mutating the canonical Party. `ApplicationSecurityAndFoundationTests` covers `PartyDirectory_DeniedPermissionsAreSecurityAuditedBeforeRejecting` and `PartyDirectory_UpdateIdentityAudit_UsesOriginalKindBeforeMutation`; the project-customer denial path is also covered. This is not a remaining Phase 0 defect.
5. **Planned Future Role & Permission Scope (`PLANNED`):** Finance treasury approval (`FINANCE_OFFICER`), Chantier situation verification (`SITE_ENGINEER`), notarial contract verification (`LEGAL_OFFICER`), and SCF journal posting/period close will introduce dedicated permissions enforced strictly with SoD before Phases 2–4.


## P1-07 — Financial project-document read authorization

For every actor other than the single `SYSTEM_ADMIN`, listing and downloading a project document whose category is `Financial` requires an explicit project membership with `CanViewFinancials = true`. The `ProjectManager` project role does not bypass this read requirement. This is aligned with ADR-0011, which requires an explicit `CanViewFinancials` capability for financial project data.

This rule applies to read/list and download only. Existing upload authorization is unchanged, including the existing `ProjectManager` upload behavior. Customer identity-document (`KYC`) isolation remains a separate check requiring `customers.read`, and the `SYSTEM_ADMIN` behavior is unchanged.

When a list response omits Financial documents due to missing capability, the attempt is recorded as `ACCESS_DENIED` against the project. A direct download attempt returns `PROJECT_DOCUMENT_ACCESS_DENIED` and records `ACCESS_DENIED` against the stored file. The Vite-only preview applies the same rule and audit behavior; it remains a simulator, not production authorization evidence.


### P1-07 verification evidence

Implementation/test commit `4b04bd9dcf0dec806def7780a9d0b22d52d21878` is merged in [PR #87](https://github.com/younestech31/PROMO-GEST/pull/87) at main SHA `b41d34aae03e1549ca1963a23d92643ff91bf393`. Final PR head `8dc81b0bc74629d125c01f2549caec1370bd2ec1` passed PR CI [#766](https://github.com/younestech31/PROMO-GEST/actions/runs/44123351434) 3/3 (Domain 34/34, Application 21/21, PostgreSQL 18 Integration 32/32, restore drill, frontend/static hosting and Windows publish). Post-merge main CI [#767](https://github.com/younestech31/PROMO-GEST/actions/runs/44123972890) also passed all 3 jobs on the exact merge SHA. This evidence does not establish manual installation/browser acceptance or production deployment.


## P1-18 — Mandatory temporary-password rotation (implementation pending verification)

The current implementation branch adds `MustChangePasswordAtNextLogin` and `PasswordChangeRequiredUntilUtc` to `users`. Accounts created through `UserManagementService.CreateEmployeeAsync` and accounts reset through `ResetEmployeePasswordAsync` receive a temporary credential deadline 24 hours in the future. Existing users are backfilled to `false` by the additive migration.

A temporary session receives no roles, permissions, or organization fiscal/contact data. `PasswordChangeRequiredMiddleware` rejects every API request except `GET /api/auth/me`, `GET /api/auth/csrf`, `POST /api/auth/change-password`, `POST /api/auth/logout`, and health checks; ordinary non-API GET routes are allowed only to serve the SPA shell. The change endpoint is CSRF-protected and rate-limited. It verifies the temporary password, applies the existing password policy, disallows reuse, rotates the SecurityStamp, revokes every session, writes a secret-free audit event, and requires fresh login.

**Truth boundary:** branch `security/p1-18-password-lifecycle`; PR and CI not yet opened. This is not a verified capability or release acceptance until PostgreSQL 18 migration/backfill and end-to-end tests, frontend strict checks/build, all 3 CI jobs, and exact post-merge main CI pass.
