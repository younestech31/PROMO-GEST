# PROMO GEST — P2-01 K-Min Metadata & Lifecycle Design

**Document Role:** Phase 2 first-batch design specification for completing the K-Min document lifecycle — metadata update, category taxonomy enforcement, soft-archive/restore, integrity retention and audit. Design and planning only.
**Authority:** [PHASE-2-SCOPE-AND-SEQUENCE.md](PHASE-2-SCOPE-AND-SEQUENCE.md) (owner decision **D-016**, WP1, deliverable #2); [MODULE-CATALOG.md](MODULE-CATALOG.md) Domain K; [REQUIREMENT-TRACEABILITY.md](REQUIREMENT-TRACEABILITY.md) REQ-K01/REQ-K02; [SECURITY-AND-PERMISSIONS.md](SECURITY-AND-PERMISSIONS.md) document permission matrix; [DOMAIN-MODEL.md](DOMAIN-MODEL.md) §2 (`stored_files`).
**Status vocabulary:** the six-state taxonomy of [MASTER-BLUEPRINT.md](MASTER-BLUEPRINT.md) applies to every implementation claim below. Everything in sections 3–11 is `PLANNED` until implemented and re-stated with its true capability state.
**Evidence boundary:** this document changes no code, schema, permission or runtime. It does not close any task, does not constitute acceptance, and does not authorize deployment. The companion access-link design is [P2-02-DOCUMENT-LINK-ACCESS.md](P2-02-DOCUMENT-LINK-ACCESS.md).
**Implementation status (11 December 2026):** the first vertical slice of sections 3–11 is now implemented (metadata edit, reclassification capability gates, soft-archive/restore lifecycle, `includeArchived` gating, `DELETE` → 405, audited denial paths and the automated cases of the §11 matrix) — capability `PARTIALLY_IMPLEMENTED`, see REQ-K02 in [REQUIREMENT-TRACEABILITY.md](REQUIREMENT-TRACEABILITY.md). §10 concurrency is realized with the repository-standard `ConcurrencyStamp` optimistic token (EF `IsConcurrencyToken` — a PostgreSQL-suitable expected-stamp check, explicitly not SQL Server `rowversion`); the §10 `xid8` proposal is superseded by this repo-consistent mechanism. `DocumentLink` (P2-02) and retention-class automation remain `PLANNED`; the bilingual metadata/lifecycle UI sub-tab is now implemented (metadata edit, archive/restore with documented reasons, archived-state visibility and concurrency-stamp conflict handling) and its manual acceptance checklist stays open in the Manual Verification Register. This line records state only; it grants no acceptance and no deployment authorization.

---

## 1. Current reality — what already exists (K-Min base, `IMPLEMENTED_AND_VERIFIED` upload/list/download)

The `stored_files` table and its services exist today (REQ-K01). Exact current columns of `StoredFile`:

| Column (EF/PG name) | Type | Notes |
| --- | --- | --- |
| `id` | `uuid` | PK (`BaseEntity`) |
| `original_file_name` | `string` | Client-supplied name, retained for audit identity |
| `stored_relative_path` | `string` | Local storage path (local-first; no cloud) |
| `content_type` | `string` | Whitelisted types only |
| `size_bytes` | `long` | 25 MiB file-content cap (26 MiB endpoint limit; Kestrel 30,000,000 bytes) |
| `sha256_checksum` | `string` | Verified on upload and on every download |
| `category` | `string` | Default `Other`; capability-scoped taxonomy (section 4) |
| `description` | `string?` | Free text |
| `is_customer_identity_sensitive` | `bool` | Default `true`; classified at upload |
| `requires_sensitivity_review` | `bool` | Legacy uploads queue for human classification |
| `scope` | `StoredFileScope` | `Organization` \| `Project` |
| `project_id` | `uuid?` | Project scope owner |
| `uploaded_by_user_id` | `uuid` | Uploader |

Live behaviour today: `GET/POST /api/projects/{id}/documents`, `GET .../documents/{fileId}/download` with SHA-256 verification (`ProjectDocumentService`, `LocalFileStorageService`); extension whitelist; category scoping by `ProjectMember` capability; `customers.read` isolation for customer identity files (mirrored in `dev-api-middleware.ts`). **There is no metadata edit endpoint, no archive state and no structured entity linking yet.**

## 2. Scope of P2-01 — and explicit non-goals

**In scope:** metadata update; category reclassification rules; soft-archive/restore lifecycle; concurrency behaviour; audit for sensitive read/write/refuse; integrity retention; additive migration with rollback; PostgreSQL 18 and frontend test plan.

**Out of scope (explicit):**
- `DocumentLink` structured linking — designed separately in [P2-02-DOCUMENT-LINK-ACCESS.md](P2-02-DOCUMENT-LINK-ACCESS.md).
- K-Full retention policies, legal-hold tags, cold storage and bulk export — Phase 5 (`PLANNED`).
- **Physical deletion of file bytes.** K-Min never deletes bytes. Any future purge is a K-Full, owner-approved, reviewed operation.
- Any change to seeded permissions, roles, CSRF, sessions or the audit trigger.

## 3. Proposed metadata model additions (`PLANNED`)

| Column / behaviour | Type | Rule |
| --- | --- | --- |
| `description` (edit) | `string?` | Editable within length cap; every edit audited (old → new) |
| `category` (reclassify) | `string` | Only per section 4 rules; audited |
| `lifecycle_state` | enum | `Active` \| `Archived` (soft). Default `Active` |
| `archived_at_utc` / `archived_by_user_id` / `archive_reason` | set on archive | Required reason code + free text; immutable while archived |
| `restored_at_utc` / `restored_by_user_id` / `restore_reason` | set on restore | One restore per archive episode; append-only history |
| `retention_class` | `string?` | Assigned manually; **no automatic purge rule is encoded** (owner retention decision is still open — see section 5.3) |
| `concurrency_stamp` | `uuid`/token | Metadata edits are optimistic-concurrent; a stale edit gets `409 Conflict` (`FILE_STALE_METADATA_UPDATE`) and changes nothing |

**Bytes immutability:** `original_file_name`, `stored_relative_path`, `content_type`, `size_bytes` and `sha256_checksum` are **not editable**. Metadata operations never rewrite file bytes; the SHA-256 recorded at upload remains the integrity anchor and is re-verified on every download, including after archive/restore.

## 4. Category taxonomy and reclassification rules

The existing taxonomy (enforced today on read/upload) is authoritative and is not extended by P2-01:

| Category | Read capability gate (`ProjectMember`) | Reclassification gate (proposed) |
| --- | --- | --- |
| `Financial` | `CanViewFinancials` | `files.write` + `CanManageDocuments` + `CanViewFinancials` |
| `Commercial` | `CanManageSales` | `files.write` + `CanManageDocuments` + `CanManageSales` |
| `Engineering`, `Plans` | `CanManageConstruction \|\| CanManageDocuments` | `files.write` + `CanManageDocuments` + (`CanManageConstruction \|\| CanManageDocuments`) |
| `Permits` | `CanManageConstruction \|\| CanManageDocuments` | same as Engineering/Plans |
| `Legal`, `LandAndTitle` | `CanManageDocuments` | `files.write` + `CanManageDocuments` |
| `Correspondence`, `Other` | `CanManageDocuments` | `files.write` + `CanManageDocuments` |

- `SYSTEM_ADMIN` keeps the existing category bypass.
- Reclassification must apply the **target** category's gate (moving a file into `Financial` requires `CanViewFinancials`), and is refused + audited otherwise (`FILE_RECLASSIFY_DENIED`).
- **Sensitivity flag** (`is_customer_identity_sensitive`) is not a category. Changing it requires `customers.read` + `CanManageDocuments` and follows the existing human-review model (`ReviewLegacySensitivity` pattern): one decision, conflict on repeat (`FILE_SENSITIVITY_ALREADY_REVIEWED`).

## 5. Soft-archive lifecycle (`PLANNED`)

```text
        (upload)                (archive: reason required)
[New] ───────────► [Active] ─────────────────────────► [Archived]
                    ▲   │                                │
                    │   │ (metadata edit allowed)        │ (metadata edit: description only)
                    │   ▼                                ▼
                    └─ [Restored] ◄──── (restore: reason) ┘
```

### 5.1 Transitions

| Transition | Actor gate | Effects | Idempotence / conflict |
| --- | --- | --- | --- |
| `Active → Archived` | `files.write` + `CanManageDocuments` + target-category gate | Sets archive fields; file disappears from the default list; links (P2-02) are preserved; bytes untouched | Re-archive of an archived file: `409` (`FILE_ALREADY_ARCHIVED`); stale stamp: `409` |
| `Archived → Active` (restore) | same as archive | Sets restore fields; returns to default list | Restore of an active file: `409` (`FILE_NOT_ARCHIVED`); one restore per archive episode, history append-only |
| metadata edit while `Archived` | same | `description` and `retention_class` only; category and sensitivity are frozen while archived | audited like any edit |

### 5.2 Effects of archiving (design rules)

- Archived files stay in `stored_files` and on local disk with their SHA-256 intact.
- Default document list excludes archived files; an explicit `includeArchived=true` filter shows them to actors holding `files.read` + `CanManageDocuments`.
- **Download policy (proposed default):** an archived file remains downloadable to actors who passed the same category + sensitivity gates as for active files (archive is not an access-control boundary). This default is a design choice, not a legal rule; it can be tightened by owner decision without schema change.
- Archiving is never a substitute for a legal hold (K-Full, Phase 5).

### 5.3 Retention decision — open owner decision

The backlog acceptance requires soft-archive/restore **"per retention decision"**. No retention period, expiry or purge rule is encoded in P2-01. `retention_class` is a manual label only. Automatic retention/purge remains `PLANNED` (K-Full) and requires an owner decision plus, where records touch statutory contracts, P2-03 practitioner context.

## 6. Integrity and storage boundary

- SHA-256 recorded at upload is immutable and verified on every download (existing behaviour retained).
- Storage remains local (`LocalFileStorageService`); no customer/business data to cloud (D-016 hard gate 6).
- Archive/restore must not move or rewrite bytes; `stored_relative_path` never changes.

## 7. Audit requirements

New append-only `audit_logs` events (same transaction as the mutation):

| Event | Trigger | Metadata (no PII) |
| --- | --- | --- |
| `FILE_METADATA_UPDATED` | description/category/retention edit | changed fields old → new, file id, project id |
| `FILE_ARCHIVED` | soft archive | reason code + note, actor |
| `FILE_RESTORED` | restore | reason, actor |
| `FILE_RECLASSIFY_DENIED` | refused reclassification | target category, gate failed |
| `FILE_ARCHIVE_DENIED` / `FILE_RESTORE_DENIED` | refused lifecycle op | gate failed |
| `FILE_DOWNLOAD` (existing) | download | retained; sensitive downloads keep current logging |

Per ADR-0009, audit metadata never carries identity-document contents or other PII. Sensitive read/write/refuse paths are always audited.

## 8. Permissions

No new permissions are introduced. Gates reuse the existing seeded set: `files.read`, `files.write`, `customers.read`, `ProjectMember` capabilities (`CanManageDocuments`, `CanViewFinancials`, `CanManageSales`, `CanManageConstruction`), and the `SYSTEM_ADMIN` bypass. Customer identity files keep the `customers.read` isolation on every new endpoint exactly as on the existing ones.

## 9. API surface (`PLANNED`)

| Endpoint | Purpose | Gate |
| --- | --- | --- |
| `PUT /api/projects/{id}/documents/{fileId}` | metadata update (description, category, retention_class) | section 4/8 |
| `POST /api/projects/{id}/documents/{fileId}/archive` | soft archive (reason required) | section 5.1 |
| `POST /api/projects/{id}/documents/{fileId}/restore` | restore (reason) | section 5.1 |
| `GET /api/projects/{id}/documents?includeArchived=true` | explicit archived listing | `files.read` + `CanManageDocuments` |

`DELETE .../documents/{fileId}` is **not** provided: deletion of bytes is out of K-Min scope. A DELETE request maps to `405 Method Not Allowed` with a stable code (`FILE_HARD_DELETE_NOT_SUPPORTED`), so no client can mistake archive for destruction. All endpoints mirror in `dev-api-middleware.ts` for preview parity.

## 10. Concurrency and failure behaviour

- Metadata/lifecycle writes carry `ExpectedConcurrencyStamp`-style optimistic concurrency: one winner, `409` losers, no partial writes.
- Audit record and state change commit in one EF transaction (audit-before-exception for refusals, per the existing pattern).
- Archive and restore are idempotent per state: repeat calls conflict with a stable code rather than double-writing history.

## 11. Migration, PostgreSQL 18 tests and rollback

- **Migration:** one additive migration adding the columns in section 3 (nullable/backfilled `lifecycle_state = 'Active'`, `retention_class` null). No data rewrite, no permission seeding.
- **Down:** fails closed with PostgreSQL SQLSTATE `55000` if any stored file is not at the migration defaults — non-`Active` lifecycle state, any archive/restore metadata, or a non-null `retention_class`. This prevents a rollback from silently erasing an archive/restore episode and allowing the next Up migration to backfill the same file as `Active`. Down drops the added columns only when no non-default K-Min lifecycle metadata exists; after the feature has been used, rollback requires an explicit data-preserving recovery/reconciliation procedure. No dependent objects are removed (links arrive in P2-02 and are separately reversible).
- **Test matrix (to prove before any capability claim):**

| # | Case | Expected |
| --- | --- | --- |
| 1 | metadata edit happy path | fields change, audit row, SHA/path unchanged |
| 2 | stale-stamp concurrent edit | one winner, one `409`, single audit row |
| 3 | reclassify into `Financial` without `CanViewFinancials` | `403` + `FILE_RECLASSIFY_DENIED`, no change |
| 4 | archive → list default hides → `includeArchived` shows | visibility rules hold |
| 5 | restore → re-archive → double restore | second restore `409`, history append-only |
| 6 | identity file: edit/archive/download without `customers.read` | denied + audited on every path |
| 7 | download after archive/restore | SHA-256 still verifies |
| 8 | migration Up/Down then Up | Down refuses with SQLSTATE `55000` while archive/restore/retention metadata exists; default-only rollback then Up leaves existing rows readable |

Frontend suites cover the planned sub-tabs (metadata edit, archive/restore) with Vite-preview parity. Manual bilingual acceptance checklist runs only after the automated matrix passes; until then the capability stays `IMPLEMENTED_NOT_VERIFIED` at best.

## 12. Acceptance criteria mapping (backlog record P2-01)

| Acceptance item | Where designed |
| --- | --- |
| metadata update + soft archive/restore per retention decision | §3, §5 (retention decision open — §5.3) |
| clear states and concurrent behaviour | §5, §10 |
| audit for sensitive read/write/refuse | §7 |
| SHA-256 integrity + local storage | §6 |
| permissions / ProjectMember checks | §4, §8 |
| migration / PG18 tests / rollback | §11 |
| no unreviewed real deletion | §2, §9 (no DELETE; bytes immutable) |

## 13. K-Min / K-Full boundary

| Concern | K-Min (P2-01/P2-02) | K-Full (Phase 5, `PLANNED`) |
| --- | --- | --- |
| Metadata + soft-archive | ✅ this design | — |
| Structured `DocumentLink` | ✅ P2-02 | — |
| Retention policies / auto-purge | ❌ manual label only | owner-approved policies |
| Legal hold tags | ❌ | ✅ |
| Cold storage / bulk export / cross-enterprise links | ❌ | ✅ |
| Byte deletion | ❌ never | reviewed, owner-approved, never silent |
