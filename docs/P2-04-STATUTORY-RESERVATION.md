# PROMO GEST — P2-04 Statutory Reservation Contract Lifecycle Design

**Document Role:** Phase 2 second-batch design specification for the statutory reservation contract (*contrat de réservation*, Law 11-04 Art. 27/32/33) as a first-class aggregate: state machine, FGCMPI escrow advances, cancellation/expiry paths, and its strict separation from internal unit holds. Design and planning only.
**Authority:** [PHASE-2-SCOPE-AND-SEQUENCE.md](PHASE-2-SCOPE-AND-SEQUENCE.md) (owner decision **D-016**, WP3, deliverable #5); [MODULE-CATALOG.md](MODULE-CATALOG.md) Domain F; [DOMAIN-MODEL.md](DOMAIN-MODEL.md) §sales record taxonomy (`StatutoryReservationContract` — `PLANNED`); [P2-02-DOCUMENT-LINK-ACCESS.md](P2-02-DOCUMENT-LINK-ACCESS.md) (evidence linking); [P2-03-LEGAL-REVIEW-PACKAGE.md](P2-03-LEGAL-REVIEW-PACKAGE.md) rule matrix LR-01…LR-07/LR-20/LR-22 and questions Q-01/Q-02/Q-03/Q-10/Q-11; [ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md](ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md) (source instruments).
**Status vocabulary:** six-state taxonomy of [MASTER-BLUEPRINT.md](MASTER-BLUEPRINT.md); everything below is `PLANNED` until implemented and re-stated with its true capability state.
**Evidence boundary:** this document changes no code, schema, permission or runtime. **No statutory rule is encoded.** Every legal rule below is `PROPOSED — pending P2-03 sign-off` and cites its source instrument as recorded in the domain baseline. Nothing here closes a task, constitutes acceptance, or authorizes deployment.

---

## 1. Scope and non-goals

**In scope:** the statutory reservation aggregate, its lifecycle state machine, the FGCMPI escrow-advance ledger, buyer-requested and promoter-initiated termination paths, expiry handling, statutory deadline/alert registration, evidence linkage through `DocumentLink`, permission matrix, audit events, and the planned schema/API/test matrix.

**Out of scope:** encoding any statutory threshold, retention percentage, notice period or tax rule as executable logic (all wait for recorded P2-03 sign-off — WP4 gate); the VSP contract (see [P2-05-VSP-CONTRACT-VERSIONING.md](P2-05-VSP-CONTRACT-VERSIONING.md)); the final sale deed (see [P2-06-FINAL-SALE-HANDOVER.md](P2-06-FINAL-SALE-HANDOVER.md)); any change to the implemented internal hold.

## 2. Separation from internal holds — `PROPOSED` (LR-01, Q-11)

The implemented `ProjectSalesReservation` (Domain K sales module) remains an **operational hold only**: it prevents double allocation of a `PropertyUnit` and never implies a statutory contract. The statutory reservation is a **separate aggregate** (`StatutoryReservationContract`) with its own identity, state machine, escrow ledger and evidence set.

- A hold **may** be converted into a statutory reservation (the conversion records both ids and is append-only), but the two records never merge: cancelling the contract does not silently touch the hold, and expiring the hold does not void a contract.
- No screen, document or API response may present an internal hold as a statutory contract (consumer-facing wording risk — Q-11).
- **`PROPOSED — pending P2-03 sign-off`:** confirm this separation is legally accurate and complete (LR-01).

## 3. Aggregate — `StatutoryReservationContract` (`PLANNED`)

Proposed columns (types follow [DATABASE-DESIGN.md](DATABASE-DESIGN.md) conventions; exact naming settles at implementation):

| Column | Type | Notes |
| --- | --- | --- |
| `id` | `uuid` | PK |
| `project_id` | `uuid` FK `projects` | Scope; cross-project links impossible |
| `property_unit_id` | `uuid` FK `property_units` | Reserved unit |
| `project_customer_id` | `uuid` FK `project_customers` | Reserver (buyer party via `Party`) |
| `source_hold_id` | `uuid?` FK `project_sales_reservations` | Optional conversion provenance (append-only) |
| `contract_number` | `varchar(50)` | Controlled numbering, unique per project |
| `signed_at_utc` | `timestamptz?` | Set only at signature transition |
| `notary_office` / `notary_document_reference` | `varchar?` | **PROPOSED** content (LR-02) |
| `escrow_account_reference` | `varchar` | FGCMPI account opened in the reserver's name (LR-04) |
| `advance_amount_dzd` | `numeric(18,2)` | Escrowed advance; never promoter free cash (LR-04/LR-22) |
| `advance_cap_flagged` | `bool` | Over-cap attempt flag for refusal — the cap rule itself is **PROPOSED** (LR-03, ≤ 20% pending confirmation) |
| `state` | `varchar(32)` | See §4 |
| `termination_ground` | `varchar(32)?` | `BuyerRequest` / `PromoterNonPerformance` / `Expired` |
| `retention_amount_dzd` | `numeric(18,2)?` | Computed from the **recorded** rule, never hard-coded (LR-06 — 15% pending confirmation) |
| `created_by_user_id`, `created_at_utc`, `updated_at_utc`, `concurrency_stamp` | standard | Repository conventions |

Unique/consistency constraints (`PROPOSED`): unique active `(property_unit_id)` per project (one live statutory reservation per unit), unique `contract_number` per project, `CHECK (advance_amount_dzd >= 0)`, escrow-release fields atomic with the release event (P2-02 §2 `ck_`-style pairing).

## 4. State machine (`PROPOSED — pending P2-03 sign-off`)

```
Draft ──sign──► EscrowPending ──escrow confirmed──► Active ──convert──► ConvertedToSale (→ P2-06)
  │                  │                                 │
  └──void──► Void    └──expiry──► Expired               ├─buyer request──► TerminatedByBuyer
                                                       └─promoter notices──► TerminatedByPromoter
```

- Every transition is an append-only `StatutoryReservationEvent` row (type, actor, occurred_at, evidence links, payload) plus one audit record; the aggregate row only mirrors the current state. No transition is ever overwritten.
- **Sign** requires the mandatory-content checklist of **PROPOSED** LR-10 items applicable to reservations (exact list pending Q-03) and promoter-eligibility metadata (LR-11).
- **Buyer-request termination** (`PROPOSED`, LR-06): records ground `BuyerRequest`; the retention computation (basis, rounding, exceptions) is a **recorded rule parameter**, not code — pending confirmation of the 15% figure and its base.
- **Promoter termination** (`PROPOSED`, LR-07): requires two stored judicial-officer notice events (service evidence linked as files), each with its one-month response window, unanswered, before the transition is enabled. The ERP records facts and alerts; it never concludes the legal effect.
- **Expiry** is a recorded date rule + alert; whether expiry needs a notice is **PROPOSED** pending review (LR-20).
- **Convert** (to VSP or final sale) links the successor contract and closes the reservation without deleting history.

## 5. FGCMPI escrow advances (`PROPOSED`, LR-04/LR-22; Q-01/Q-02)

- `EscrowDeposit` / `EscrowRelease` events (append-only) track the advance in the reserver's FGCMPI account. Escrowed funds are **never** promoter receipts: the promoter `PaymentReceipt` path (Domain F collections, P2-05) stays physically separate.
- **Release** is enabled only against the recorded delivery + remainder-payment evidence chain (P2-06); the release event names the delivery record it settles.
- **No VAT/tax rule is encoded** (LR-22). Whether an escrowed advance creates a tax event before release is open (Q-01); each flow's receipt/invoice treatment is open (Q-02). The schema stores amounts, dates and document links only.

## 6. Statutory deadlines & alerts (`PROPOSED`, LR-20)

The event register tracks (with alerts, never automatic legal determinations): sale-deed window after provisional acceptance (≤ 3 months — LR-08, implemented in P2-06), the two one-month notice windows (LR-07), and any reservation validity window confirmed by the review. Each alert is an audit-visible `StatutoryDeadlineAlert` row tied to the contract.

## 7. Evidence linkage (P2-02)

Contract documents (signed model, escrow proof, notices served, termination/retention evidence, release evidence — P2-03 §5) are K-Min files linked per [P2-02-DOCUMENT-LINK-ACCESS.md](P2-02-DOCUMENT-LINK-ACCESS.md).

**Design decision (PROPOSED):** the current `DocumentLink` vocabulary has no statutory-reservation target (`HOLD_ATTACHMENT` targets internal holds only). The recommended route is an **additive** extension in the P2-04 implementation slice: a `statutory_reservation_id` typed FK column plus one role (`RESERVATION_CONTRACT_ATTACHMENT`) with the same single-target/role↔target CHECKs and target-scoped partial unique index pattern. The alternative (reusing `sales_contract_id`) would blur the LR-01 separation and is not recommended. No change ships until the P2-04 implementation slice (WP4 gate).

## 8. Permissions & audits (planned)

| Action | Gate |
| --- | --- |
| List/get contracts | `projects.read` + project membership + `customers.read` for identity docs (P2-02 gates on every resolution path) |
| Create/sign | `sales.reservations.manage` (or a dedicated `sales.contracts.manage` — decided at implementation) + promoter-eligibility prerequisites |
| Terminate/convert/escrow events | same manage gate + documented reason + evidence link requirement |

Audit events (append-only): `STATUTORY_RESERVATION_CREATED`, `_SIGNED`, `_ESCROW_RECORDED`, `_ESCROW_RELEASED`, `_NOTICE_RECORDED`, `_TERMINATED`, `_CONVERTED`, `_DEADLINE_ALERT`, plus denial events mirroring the P2-01/P2-02 `*_DENIED` pattern.

## 9. Planned test matrix

Domain: state-machine transitions and guards (double-sign refusal, notice-window gating, retention computed from the recorded parameter, conversion once-only). Application: gate order + audits + hold/contract separation invariants. PostgreSQL 18: CHECKs/uniqueness, Down/Up, no orphan links. UI: bilingual contract screens with documented reasons and conflict handling per the P2-01b conventions. All cases `PLANNED` — encoded only after P2-03 sign-off (WP4).

## 10. Acceptance map

Automated coverage per §9 plus the manual acceptance checklist in the Manual Verification Register; practitioner confirmation of LR-01…LR-07/LR-20/LR-22 recorded in the DECISION-LOG Practitioner Sign-Off Register before any rule above leaves `PROPOSED`.
