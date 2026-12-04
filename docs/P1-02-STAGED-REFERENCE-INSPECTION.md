# P1-02 — read-only staged reference inspection

> **RETIRED — OWNER WITHDRAWAL (2026-11-29):** P1-02 was permanently withdrawn from PROMO-GEST scope. This document is retained as historical/audit context only. Its capture, packaging, import, staged-inspection and activation procedures are not operational instructions and must not be run. No commune export/import/seed/migration, staged API/UI serving or activation is authorized under P1-02. The separate public `GET /api/reference/administrative-units` remains limited to the approved static 69-Wilaya catalogue with `communesCount = 0`. Existing PostgreSQL schema/migrations and historical evidence are retained unchanged; their presence does not authorize use.


## Delivered boundary

An active **System Administrator** can inspect a staged snapshot from the
territorial-reference screen, in Arabic or French, by explicitly opening the
paginated imported-version directory and choosing a version **for inspection**, or
using the complete `sheets-sha256-<64 lowercase hex characters>` ID in the import
receipt. This is
an inspection tool, **not activation**. It does not enumerate private snapshots
for anonymous users, add a write endpoint or change setup/organization/project
validation. The anonymous `/api/reference/administrative-units` remains the
existing canonical 69-wilaya catalogue with zero published communes.

The database runtime role retains SELECT-only privileges on the six reference
tables. No new migration, reference grants, activation flag/pointer, legal date,
identity conversion or automatic import is introduced.

## Operator workflow

1. Stage a separately verified package using the [operator importer](P1-02-REFERENCE-IMPORT.md).
   Retain the package, identity map and import receipt. Do not treat synthetic CI
   fixtures as the adopted source or as an operational import.
2. Sign in as the active System Administrator and open the territorial reference.
3. Choose **Browse imported versions** / **استعراض النسخ المستوردة**. The directory
   loads only after that action. It shows full IDs, claimed capture time (UTC),
   declared counts and the explicit not-activated status. Inspect a listed version,
   or paste the complete receipt snapshot ID into the existing form. No version is
   automatically selected, activated, persisted as a preference or injected into a
   business form. Directory counts are **declared metadata**, not reconciled stored
   counts. Ordering by claimed capture time is not import/approval chronology.
4. Compare the canonical-content and manifest SHA-256 values, claimed workbook
   identifier, claimed capture timestamp and declared/stored counts with the
   retained package and receipt. Capture time is **not a legal effective date**.
5. Browse communes by explicit parent wilaya, literal code/name/observed daira or
   alias search, and pages of 50. Original AR/FR names remain separate from alias
   labels/evidence. Stable UUIDs are displayed separately from source codes.
   A null seat/date/evidence is displayed as unknown, never as false or a made-up
   date. Parent identities come from the stored relation, not code prefixes.
6. A missing/removed snapshot is an error, not a valid empty catalogue. Retry a
   transient read failure explicitly; no retry changes or activates data.

A successful count comparison only compares stored counts with the snapshot's
metadata, including per-wilaya commune counts, summed declared daira counts and
distinct observed `(wilaya identity, Arabic daira name, French daira name)` tuples.
It is **not** byte-by-byte package verification, hash recomputation, a source
signature, legal approval or publication approval. The accepted declared/observed
daira residual remains visible rather than being silently corrected.

## API and security

- `GET /api/reference/staged?page=1&pageSize=10` returns a bounded directory with
  page/count/total pages and summary items (ID, claimed UTC capture timestamp,
  `StagedNotActivated`, declared wilaya/commune/alias counts). `pageSize` is 1–50,
  page is positive, and offset overflow is refused. Sort is claimed capture time
  descending, then snapshot ID ascending to break ties deterministically. It
  projects only version metadata; open full inspection to reconcile stored rows.
  A genuinely empty database returns an empty directory; an out-of-range page can
  be empty with a positive total. The UI distinguishes both from failed reads.
- `GET /api/reference/staged/{snapshotId}` returns provenance claims, declared and
  stored counts, count comparison and version-scoped wilayas.
- `GET /api/reference/staged/{snapshotId}/communes` accepts `wilayaCode`, `q`,
  `page` (default 1) and `pageSize` (default 50, maximum 100). `q` is at most 100
  characters after trimming; `%`, `_` and backslash are literal search input, not
  SQL wildcard controls. Ordering is source code then stable identity.
- All three endpoints require authentication and reload the actor from storage on
  every request. Only an active System Administrator is permitted; a role with
  audit/project permissions is not sufficient. Authorization precedes snapshot
  and filter validation. Denials are audited, and failed audit persistence fails
  closed. Responses use `no-store`; there is no browser persistent data cache.
- Each repository read runs inside a read-only repeatable-read transaction using
  the configured EF execution strategy. Metadata/counts or page/count cannot mix
  a removed/reimported version within one response. Separate HTTP requests can
  still observe an intervening removal and return 404; this is handled explicitly.
- The restricted panel never mounts for an inactive or non-system-admin session.
  Actor/stamp changes remount it; revocation unmounts it. Pending requests are
  aborted and late results ignored. A 401/403 clears all inspected data and shows
  a session/permission message. Language changes do not refetch or discard filters.
- Directory paging, refresh, close, actor/stamp change or revocation abort pending
  requests; stale list results cannot appear under new page numbers. Directory
  401/403 clears the entire inspection panel; inspection 401/403 also unmounts and
  aborts a pending directory read. Refresh never silently selects another version.
  Separate HTTP requests are not a pinned database snapshot: a version removed
  after listing still returns the existing explicit 404 when inspected. Reopen
  starts a fresh page 1; language changes do not refetch the directory.
- Only GET endpoints are added; existing canonical CSRF handling is unchanged.

## Verification and remaining work

Added application tests cover authorization-before-validation, audited denials,
missing snapshots, bounds/overflow/ASCII-code validation and normalized literal
queries. Added PG18 integration coverage exercises the real authenticated API and
SELECT-only runtime role, provenance/counts, stable identity and original versus
alias labels, null seats/dates, literal/AR/FR filters, pages, missing/removed
versions, mismatch warning and unchanged anonymous catalogue. Fixtures are
synthetic and must not be represented as adopted-source import evidence.

Six rendered component tests cover AR/FR inspection, retry, paging/filter races,
late-result cleanup, permission/session changes, removal and language stability.
They are component tests, **not manual owner AR/FR acceptance**. The local sandbox
has no .NET SDK or PostgreSQL; no local server/PG success is claimed. Inspection
head `7cc8f7e92d84371b04f9b9c5258f212a3495e4b4` subsequently passed all reported
PR307 checks: PR CI46164230193 / CodeQL46164230157 and push CI46164225826,
including build, application/integration/PG18 tests, browser/recovery, Windows,
four-profile HTTPS rehearsal/restart and evidence export. This supersedes the
inspection slice's pending checkpoint. It does not validate newer capture-adapter
changes, prove adopted-source import or substitute for manual/legal acceptance.

### Imported-version directory increment

The new directory is implemented across contracts, application authorization,
SELECT-only EF read repository, controller, API client and AR/FR UI. Application
coverage adds directory bounds/overflow, denial-before-validation, exact paging
and active-actor reload. PG18 coverage adds authenticated/no-store discovery,
metadata-only declared counts, deterministic timestamp ties, pages/empty/out-of-range
and invalid bounds, deletion/refresh and unchanged public catalogue. These new
.NET/PG18 cases require the new head's CI; they were not run locally.

Nine new rendered cases cover AR/FR discovery, explicit inspect action/no default
selection, declared-only labels, failure versus empty, retry, paging/refresh/close
races, stale-result suppression, language stability, unauthorized no-mount,
actor/stamp changes and cross-panel 401/403 cleanup. Together with six existing
inspection cases, all 15 rendered cases passed locally. The full frontend suite
passed **218/218**, with TypeScript, production build, lint ratchet, docs baseline,
hygiene and diff checks passing. No local SDK/PostgreSQL or manual visual AR/FR
acceptance is claimed.

Previous exact head `1f5e638b47b605081e90b9125eb4f2618efc95d5` now completed
PR CI46174363242, push CI46174355994 and CodeQL46174363239 successfully, including
.NET/PG18 and production HTTPS evidence export. That supersedes its earlier pending
status, not the new directory implementation's pending CI or actual-source gates.
The raw capture journal is absent in this workspace; its 45-chunk aggregate remains
historical metadata, not a recoverable dataset. See the capture recovery notice.
This directory enumerates **database-staged versions only**, not missing journal
chunks or unimported Sheets captures.

P1-02 remains In Progress. Full adopted Sheets capture and verifiable package,
reviewed retained identity map, actual-source staging/rehearsal, activation design
and shared server-owned published reference for setup/organization/project/preview
remain outstanding. Owner import approval is not being reopened; production
operations and deferred manual/legal acceptance retain their separate boundaries.
