# PROMO GEST — P2-05 VSP Contract & `ContractVersion` Design

**Document Role:** Phase 2 second-batch design specification for the *Vente sur Plan* (VSP) contract and its immutable version chain: co-buyer shares, payment obligations and milestone-linked tranches, cession/résiliation, and price-revision deltas. Design and planning only.
**Authority:** [PHASE-2-SCOPE-AND-SEQUENCE.md](PHASE-2-SCOPE-AND-SEQUENCE.md) (owner decision **D-016**, WP3, deliverable #6); [MODULE-CATALOG.md](MODULE-CATALOG.md) Domain F; [DOMAIN-MODEL.md](DOMAIN-MODEL.md) §sales record taxonomy (`VspContract`, `ContractVersion`, `ContractPartyRole`, `PaymentObligation`, `ConstructionMilestoneEvidence`, `PaymentReceipt` — `PLANNED`); [P2-02-DOCUMENT-LINK-ACCESS.md](P2-02-DOCUMENT-LINK-ACCESS.md); [P2-03-LEGAL-REVIEW-PACKAGE.md](P2-03-LEGAL-REVIEW-PACKAGE.md) LR-09…LR-19/LR-21 and questions Q-04…Q-10; [ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md](ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md).
**Status vocabulary:** six-state taxonomy of [MASTER-BLUEPRINT.md](MASTER-BLUEPRINT.md); everything below is `PLANNED` until implemented and re-stated with its true capability state.
**Evidence boundary:** this document changes no code, schema, permission or runtime. **No statutory rule is encoded.** Every legal rule below is `PROPOSED — pending P2-03 sign-off` and cites its source instrument as recorded in the domain baseline. Nothing here closes a task, constitutes acceptance, or authorizes deployment.

---

## 1. Scope and non-goals

**In scope:** the `VspContract` aggregate, the immutable `ContractVersion` chain, co-buyer/representative roles and shares, the works-linked payment-obligation schedule, milestone evidence and due triggers, price-revision amendments, cession/novation/résiliation as append-only amendments, prerequisite eligibility checklists, receipts/allocation/refund separation, permission matrix, audits, and the planned schema/API/test matrix.

**Out of scope:** executable statutory thresholds/percentages (WP4 gate after P2-03); the internal hold and statutory reservation ([P2-04-STATUTORY-RESERVATION.md](P2-04-STATUTORY-RESERVATION.md)); the final sale deed and handover ([P2-06-FINAL-SALE-HANDOVER.md](P2-06-FINAL-SALE-HANDOVER.md)).

## 2. Aggregates (`PLANNED`)

### 2.1 `VspContract`
Contract identity and lifecycle state (`Draft → PrerequisitesPending → Signed → (Active → Delivered | Terminated | Converted)`), one `property_unit_id`, project scope, sale price (`numeric(18,2)`), signature metadata (authentic form — **PROPOSED**, LR-09), registration/publicity references (**PROPOSED** checklist pending Q-03), and promotion-guarantee/insurance references (Art. 42/54–55 prerequisites — LR-17, **PROPOSED** pending Q-06).

### 2.2 `ContractVersion` — the immutability core
Every contract state after signature is materialized as an immutable version row:

| Column | Type | Notes |
| --- | --- | --- |
| `id` | `uuid` | PK |
| `vsp_contract_id` | `uuid` FK | Parent contract |
| `version_number` | `int` | Strictly increasing per contract |
| `previous_version_id` | `uuid?` FK `contract_versions` | Chain head reference; NULL only for v1 |
| `change_kind` | `varchar(32)` | `Initial` / `Amendment` / `PriceRevision` / `Cession` / `Novation` / `Rescission` |
| `content_hash_sha256` | `char(64)` | Hash of the canonical rendered contract state |
| `effective_from_utc` | `timestamptz` | |
| `document_link_ids` | via `DocumentLink` | Version evidence (`CONTRACT_VERSION_ATTACHMENT` role) |

**Rules (`PROPOSED`):** versions are never updated or deleted (append-only, `DELETE` → 405 mirroring P2-01's FILE_HARD_DELETE_NOT_SUPPORTED stance); each amendment names its legal ground (linking to LR/Q items); the chain is verified by re-hashing at read time (integrity parity with K-Min SHA-256).

### 2.3 Supporting records
- `ContractPartyRole`: `Buyer` / `CoBuyer` / `Representative` with fractional shares (`numeric(9,6)`); **PROPOSED** constraint shares total exactly 100% for buyers (LR-21 pending Q-08); representative authority documents linked per P2-02 (`PARTY_KYC`).
- `PaymentObligation` (installment): immutable schedule per `ContractVersion`; tranche key, percentage, amount, due trigger (`construction_stage` or date), state (`Pending → Due → Settled | Reversed`).
- `ConstructionMilestoneEvidence`: submitted/reviewed/accepted progress proof (files via `MILESTONE_EVIDENCE` role) that makes a tranche `Due` — never raw percentage edits (LR-14).
- `PaymentReceipt` / `PaymentAllocation` / `RefundOrReversal`: promoter cash/bank receipts, allocation to obligations, non-destructive reversals (retention, bounced check) — physically separate from FGCMPI escrow (LR-22).

## 3. Payment schedule — `PROPOSED — pending P2-03 sign-off` (LR-14)

Decree 13-431 Art. 3 as recorded: 20% signature / 15% foundations / 35% major works / 25% all trades / 5% possession minute. The schedule is **stored per contract version** (the contract's own schedule is the operative record); the decree pattern is a proposed default template, rounding reconciling to 100%. Confirm the five triggers and lawful contract-specific deviations (LR-14). No tranche becomes `Due` without its milestone evidence; no receipt is recorded against a tranche before signature and due (LR-18 — confirm exceptions, Q-04/Q-09 context).

## 4. Prerequisites before signature state (`PROPOSED`)

A `VspContract` cannot reach `Signed` until its checklist is complete (exact lists pending Q-03/Q-06):
1. Mandatory content (LR-10): land origin, land-title number where applicable, subdivision permit, development/viability certificate, building-permit date/number — project-level facts referenced, contract-level fields stored.
2. Promoter eligibility metadata (LR-11) and the Art. 36 declared-construction-finance review memo (LR-13 — **not encoded as a generic rule**; the ERP stores the declared financing facts and requires the review's interpretation, Q-05).
3. Promotion guarantee/insurance evidence (LR-17, Q-06).
4. Authentic-form/registration/publicity metadata plan (LR-09, Q-03).

Missing items block the transition with a `VSP_PREREQUISITES_INCOMPLETE` refusal listing the gaps — a software fact, not a legal conclusion.

## 5. Amendments (`PROPOSED`)

- **Price revision** (LR-15, Law 11-04 Art. 38): only via a `PriceRevision` version recording the formula, index sources and computed delta; the stated cap (20% over initial planned price) is a **flagged recorded rule parameter** pending confirmation (Q-07: acceptable indices + exceptional-circumstances evidence). No silent recalculation ever runs.
- **Cession / novation / résiliation** (LR-21, Q-08): append-only versions with required-document checklists (pending Q-08) and party-role updates applied as new rows, never edits.
- **Buyer-requested modifications (TMA)**: same amendment path (Q-08).
- **Late-delivery penalty** (LR-19, Decree 13-431 Art. 4–6): the contract's own formula and verified inputs are stored; judicial-officer delay evidence is required; the ≤ 10% cap is a recorded parameter; **never a hard-coded generic formula**.

## 6. Document linkage (P2-02)

The four contract-side roles activate with this module: `CONTRACT_ATTACHMENT` (`sales_contract_id`), `CONTRACT_VERSION_ATTACHMENT` (`contract_version_id`), `MILESTONE_EVIDENCE`, `RECEIPT_ATTACHMENT`. Prerequisite and party evidence uses `PARTY_KYC`. Every resolution path keeps the full file-read gate set (a link is not a permission).

## 7. Permissions & audits (planned)

| Action | Gate |
| --- | --- |
| List/get contracts & versions | project membership + `files.read`-equivalent read gates + `customers.read` for identity evidence |
| Create/amend/sign | `sales.contracts.manage` (final code decided at implementation) + prerequisite completion |
| Record receipts/reversals | finance capability (`CanViewFinancials`-aligned) + documented reason |
| Milestone evidence accept | `CanManageConstruction` (parity with the P2-01 Engineering/Plans gates) |

Audit events: `VSP_CONTRACT_CREATED`, `_PREREQUISITES_COMPLETED`, `_SIGNED`, `CONTRACT_VERSION_CREATED`, `PRICE_REVISION_RECORDED`, `CESSION_RECORDED`, `RESILIATION_RECORDED`, `MILESTONE_EVIDENCE_ACCEPTED`, `PAYMENT_RECEIPT_RECORDED`, `PAYMENT_REVERSED`, `VSP_CONVERTED`, plus `*_DENIED` events.

## 8. Planned test matrix

Domain: version immutability (update/delete refused), chain integrity (hash/previous links), share-total constraint, due-trigger gating (no tranche due without accepted evidence), revision-cap flagging. Application: gate order/audits; receipt-before-due refusal (LR-18). PostgreSQL 18: chain FK + CHECKs + Down/Up + DocumentLink FK activation for the four roles (the P2-02 migration's inactive columns gain their FKs in the P2-05 migration). UI: bilingual contract/version screens per P2-01b conventions. All `PLANNED` — encoded only after P2-03 sign-off.

## 9. Acceptance map

Automated coverage per §8 plus the manual acceptance checklist (Manual Verification Register); practitioner confirmation of LR-09…LR-19/LR-21 recorded in the Practitioner Sign-Off Register before any rule above leaves `PROPOSED`.
