# PROMO GEST — P2-02 `DocumentLink` & File-Access Isolation Design

**Document Role:** Phase 2 first-batch design specification for structured document links (`DocumentLink`) and the access-isolation rules that govern them. Design and planning only.
**Authority:** [PHASE-2-SCOPE-AND-SEQUENCE.md](PHASE-2-SCOPE-AND-SEQUENCE.md) (owner decision **D-016**, WP1, deliverable #3); [MODULE-CATALOG.md](MODULE-CATALOG.md) Domain K / Domain F; [REQUIREMENT-TRACEABILITY.md](REQUIREMENT-TRACEABILITY.md) REQ-K02; [SECURITY-AND-PERMISSIONS.md](SECURITY-AND-PERMISSIONS.md) document permission matrix and PII isolation; [P2-01-KMIN-METADATA-LIFECYCLE.md](P2-01-KMIN-METADATA-LIFECYCLE.md) (metadata model this design links into).
**Status vocabulary:** six-state taxonomy of [MASTER-BLUEPRINT.md](MASTER-BLUEPRINT.md); everything below is `PLANNED` until implemented and re-stated with its true capability state.
**Evidence boundary:** no code, schema, permission or runtime change is included. Nothing here encodes a statutory rule (P2-03 gate), closes a task, or authorizes deployment.
**Implementation status (11 December 2026):** the P2-02a backend slice of sections 2–8 is now implemented — the additive `document_links` migration (six typed target FK columns, `reservation_id`/`party_id` FKs active and the four Module F/G/H columns plain until their modules ship, single-target + role↔target CHECKs, and §2's active `(file, role, target)` uniqueness realized as six target-scoped partial unique indexes `uq_document_links_active_*` — PostgreSQL's default NULLS DISTINCT semantics make a single multi-nullable-column unique index ineffective, so the index is partitioned per typed target with identical semantics), the `DocumentLink` domain entity with role↔target pairing and the supersede-only lifecycle, the `POST .../links`, `GET .../links`, `GET /api/projects/{id}/links?targetType=&targetId=`, `POST .../links/{linkId}/supersede` endpoints with the §5 full file-read gate set on every resolution path (a link is not a permission), the four §6 audit events (`DOCUMENT_LINK_CREATED`, `DOCUMENT_LINK_SUPERSEDED`, `DOCUMENT_LINK_ACCESS_DENIED`, `DOCUMENT_LINK_CREATE_DENIED`), and the domain/application/PostgreSQL 18 cases of §9 (typed CHECKs at the DB, cross-project rejection, duplicate-active refusal, supersede-and-relink, KYC isolation through links, IDOR refusal, archived-file link retention, Down/Up). Vite preview parity is implemented in `dev-api-middleware.ts`, and the P2-02b bilingual DocumentLink UI slice is now implemented (`ProjectDocumentsModal.tsx` links sub-tab: gate-aware link listing with superseded history, typed role select with the four unshipped-module roles disabled, `HOLD_ATTACHMENT` reservation target picker, `PARTY_KYC` party-directory search, and supersede with documented reason — 400/403 keep the form open, conflicts and network failures close the draft and refresh exactly once). Capability: `PARTIALLY_IMPLEMENTED` (the K-Full retention tier and the four planned target roles remain open). This line records state only; it grants no acceptance and no deployment authorization.

---

## 1. Purpose

Today a `StoredFile` reaches business records only through one hard-coded path (`ProjectCustomer.IdentityDocumentStoredFileId`) and free-text description. Phase 2 requires explicit, typed, auditable links binding files to contract-era records **before** those records exist in code:

- internal holds (`ProjectSalesReservation` — exists today),
- legal contracts and their immutable versions (planned, Module F),
- construction milestone evidence (planned, Module H),
- payment receipts (planned, Module G),
- authorized `Party` files (e.g. KYC identity, authority documents — planned extensions).

A link must be a first-class record: typed, constrained, audited, and subject to the same access gates as the file itself. **A link is not a permission.** Having a link to a file grants nothing beyond what `files.read` + category + sensitivity gates already allow.

## 2. Proposed `document_links` entity (`PLANNED`)

Single link table with **typed foreign keys** — one real FK column per allowed target type, guarded by a `CHECK` that exactly one target is set. This is deliberate: a weak polymorphic `(entity_type, entity_id)` pair cannot carry database referential integrity, so it is excluded by design.

| Column | Type | Rule |
| --- | --- | --- |
| `id` | `uuid` | PK |
| `stored_file_id` | `uuid` FK → `stored_files` | Required; `ON DELETE NO ACTION` (files are never hard-deleted in K-Min) |
| `project_id` | `uuid` FK → `projects` | Required; must equal the file's project scope |
| `link_role` | enum | Controlled vocabulary, section 3 |
| `reservation_id` | `uuid?` FK → `project_sales_reservations` | Typed target |
| `sales_contract_id` | `uuid?` FK → `sales_contracts` *(planned)* | Typed target; FK added with the Module F migration |
| `contract_version_id` | `uuid?` FK → `contract_versions` *(planned)* | Typed target |
| `milestone_evidence_id` | `uuid?` FK → `construction_milestone_evidence` *(planned)* | Typed target |
| `payment_receipt_id` | `uuid?` FK → `payment_receipts` *(planned)* | Typed target |
| `party_id` | `uuid?` FK → `parties` | Typed target (authorized Party files only) |
| `created_by_user_id` | `uuid` FK → `users` | Link creator |
| `created_at_utc` | `timestamptz` | Immutable |
| `superseded_at_utc` / `superseded_by_user_id` / `supersede_reason` | nullable set | Link retirement is an explicit audited supersede, never a silent row delete |

**Constraints:**
- `CHECK` — exactly one of the six target FK columns is non-null.
- `CHECK` — a `party_id` link requires `is_customer_identity_sensitive` handling: Party links to identity files are permitted only for the KYC/authority roles below.
- Unique partial index — one **active** (non-superseded) link per `(stored_file_id, link_role, target)`; duplicate relink supersedes the old row instead of stacking.
- Cross-project links are impossible: `document_links.project_id` must match the file's `project_id` and the target's project scope (enforced in service + a `CHECK`/trigger guard mirroring the existing deferred-trigger pattern).

## 3. Link-role vocabulary (`PLANNED`, controlled)

| `link_role` | Allowed target | Meaning |
| --- | --- | --- |
| `HOLD_ATTACHMENT` | `reservation_id` | Evidence on an internal hold (still not a statutory contract) |
| `CONTRACT_ATTACHMENT` | `sales_contract_id` | Signed/notarized instrument or annex |
| `CONTRACT_VERSION_ATTACHMENT` | `contract_version_id` | Evidence frozen to a specific immutable version |
| `MILESTONE_EVIDENCE` | `milestone_evidence_id` | Proof behind a milestone submission/acceptance |
| `RECEIPT_ATTACHMENT` | `payment_receipt_id` | Bank/cash proof for a receipt |
| `PARTY_KYC` | `party_id` | Customer/Party identity or authority document |

New roles require a schema + security review; unknown roles are rejected (`400` `DOCUMENT_LINK_ROLE_UNKNOWN`).

## 4. Lifecycle rules

| Operation | Gate | Behaviour |
| --- | --- | --- |
| Create link | `files.write` + `CanManageDocuments` + the file's **category gate** + (for `PARTY_KYC`) `customers.read` | Inserts row; audits `DOCUMENT_LINK_CREATED` |
| List links of a file/record | `files.read` + the file's category gate; targets filtered by the reader's module permissions | Links are metadata; they never bypass file gates |
| Supersede link | same as create + reason | Sets supersede fields; audits `DOCUMENT_LINK_SUPERSEDED` |
| File archived (P2-01) | — | Links remain; an archived file's links are visibly marked but not removed (no orphans) |
| Target record closed/cancelled | — | Links remain as history; no cascade delete |
| Hard delete of a link row | **never** | Only supersede; no endpoint performs row deletion |

**No orphans:** `stored_file_id` and every target FK are `NO ACTION`; with byte-deletion excluded in K-Min (P2-01 §2), a dangling link cannot be produced by any supported operation.

## 5. Access isolation — the core security rule

**Link resolution applies the full file-read gate set, in this order, on every path (API and Vite preview):**

1. Project membership (`ProjectMember`) for the link's `project_id`; non-member → `404`/`403` + audit refusal.
2. `files.read` permission.
3. Category gate of the file's category (section 4 of P2-01 / SECURITY-AND-PERMISSIONS read matrix).
4. **Sensitivity gate:** if `is_customer_identity_sensitive` → additionally require `customers.read`.
5. Target-context gate: resolving a link through a Module F/G/H record additionally requires read access to that record's module (planned modules keep rejecting with `MODULE_PLANNED` until they ship).

Failure at any step is a refusal (`DOCUMENT_LINK_ACCESS_DENIED` audit, no file metadata leaked — ADR-0009). **IDOR discipline:** link ids and file ids are unguessable UUIDs and are always authorization-checked against the caller's membership; a valid id without the gates returns refusal, never content.

### 5.1 PII / KYC isolation (unchanged policy, extended to links)

The existing rule — customer identity documents require `customers.read` even inside a project — applies verbatim when a file is reached **through** a link. A site engineer resolving a `MILESTONE_EVIDENCE` link to a file that is (or was reclassified as) identity-sensitive gets a denial, not a preview. Party links never expose a global Party file lookup: `PARTY_KYC` resolution is project-scoped and capability-scoped.

### 5.2 Proposed read matrix for links

| Reader | `HOLD_ATTACHMENT` / `MILESTONE_EVIDENCE` / `RECEIPT_ATTACHMENT` / `CONTRACT_*` | `PARTY_KYC` |
| --- | --- | --- |
| `SYSTEM_ADMIN` | full (existing bypass) | full |
| `PROJECT_DIRECTOR` / `LEGAL_OFFICER` (`files.read`, `customers.read`) | per category gate | ✅ |
| `COMMERCIAL_MANAGER` (`customers.read`) | per category gate | ✅ |
| `SITE_ENGINEER` (no `customers.read`) | per category gate | ❌ denied + audited |
| `VIEWER` (no `files.read`) | ❌ | ❌ |

## 6. Audit requirements

`DOCUMENT_LINK_CREATED`, `DOCUMENT_LINK_SUPERSEDED`, `DOCUMENT_LINK_ACCESS_DENIED`, `DOCUMENT_LINK_CREATE_DENIED` — append-only, same-transaction where applicable, metadata limited to ids, role, gate outcome (no PII, no file contents).

## 7. API surface (`PLANNED`)

| Endpoint | Purpose |
| --- | --- |
| `POST /api/projects/{id}/documents/{fileId}/links` | create link (typed body: role + exactly one target id) |
| `GET /api/projects/{id}/documents/{fileId}/links` | list links (gated, section 5) |
| `GET /api/projects/{id}/links?targetType=…&targetId=…` | reverse lookup (gated; module context) |
| `POST /api/projects/{id}/documents/{fileId}/links/{linkId}/supersede` | audited retirement (reason) |

All mirrored in `dev-api-middleware.ts` for preview parity.

## 8. Concurrency & migration

- Link create is idempotent per active `(file, role, target)`: a duplicate returns the existing active link (or `409` `DOCUMENT_LINK_EXISTS`) — no double rows.
- One additive migration per shipped target type: the six FK columns are created with the first migration but only `reservation_id`/`party_id` FKs are active initially; Module F/G/H tables arrive later and add the remaining FKs additively. `DocumentLinks.Down` fails closed with PostgreSQL SQLSTATE `55000` while any active or superseded row exists; it drops the table only when empty. A rollback after links have been created requires an explicit data-preserving recovery procedure, rather than silently discarding business associations or supersede history.
- PostgreSQL 18 tests: typed-target CHECK enforcement (two targets → rejected at DB), cross-project link rejection, supersede uniqueness, KYC isolation through links, IDOR refusals, archived-file link retention, Down refusal with rows preserved, and empty-table Down/Up stability.

## 9. Acceptance criteria mapping (backlog record P2-02)

| Acceptance item | Where designed |
| --- | --- |
| `DocumentLink`/typed FK with FK/CHECK constraints | §2, §3 |
| links for holds, contracts, versions, milestone evidence, receipts, Party KYC | §2, §3 |
| `customers.read` isolation + ProjectMember capability | §5 |
| IDOR refusal; no non-member exposure | §5 |
| no orphan links on delete/archive | §4 |
| PG18 integration + audit/restore tests | §8 |
| no weak polymorphic links; file ids are not permissions | §1, §2 |
