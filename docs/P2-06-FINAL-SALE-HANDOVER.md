# PROMO GEST — P2-06 Final Sale Deed & Handover Record Design

**Document Role:** Phase 2 second-batch design specification for the completed-property sale (*acte notarié*) and the contradictory possession/handover minute (*PV de prise de possession*): deed metadata, registration/publicity references, evidence-driven unit lifecycle closure, and the escrow-release tail. Design and planning only.
**Authority:** [PHASE-2-SCOPE-AND-SEQUENCE.md](PHASE-2-SCOPE-AND-SEQUENCE.md) (owner decision **D-016**, WP3, deliverable #7); [MODULE-CATALOG.md](MODULE-CATALOG.md) Domain F; [DOMAIN-MODEL.md](DOMAIN-MODEL.md) §sales record taxonomy (`FinalSaleDeed` — `PLANNED`); [P2-02-DOCUMENT-LINK-ACCESS.md](P2-02-DOCUMENT-LINK-ACCESS.md); [P2-03-LEGAL-REVIEW-PACKAGE.md](P2-03-LEGAL-REVIEW-PACKAGE.md) LR-05/LR-08/LR-16/LR-23 and questions Q-02/Q-03; [ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md](ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md).
**Status vocabulary:** six-state taxonomy of [MASTER-BLUEPRINT.md](MASTER-BLUEPRINT.md); everything below is `PLANNED` until implemented and re-stated with its true capability state.
**Evidence boundary:** this document changes no code, schema, permission or runtime. **No statutory rule is encoded.** Every legal rule below is `PROPOSED — pending P2-03 sign-off` and cites its source instrument as recorded in the domain baseline. Nothing here closes a task, constitutes acceptance, or authorizes deployment.

---

## 1. Scope and non-goals

**In scope:** the `FinalSaleDeed` aggregate, the `HandoverRecord` (possession minute + conformity evidence), the sale-deed deadline alert, the escrow-release/remainder-payment tail, unit lifecycle closure, conversion provenance from reservations/VSP, document linkage, permissions, audits, and the planned schema/API/test matrix.

**Out of scope:** executable statutory rules (WP4 gate after P2-03); the reservation and VSP lifecycles ([P2-04-STATUTORY-RESERVATION.md](P2-04-STATUTORY-RESERVATION.md), [P2-05-VSP-CONTRACT-VERSIONING.md](P2-05-VSP-CONTRACT-VERSIONING.md)); notarial practice itself (the ERP records facts and evidence; it performs no legal act).

## 2. Aggregates (`PLANNED`)

### 2.1 `FinalSaleDeed`
| Column | Type | Notes |
| --- | --- | --- |
| `id` | `uuid` | PK |
| `project_id` / `property_unit_id` | FK | Scope; one deed per unit (unique live constraint) |
| `source_contract_id` | `uuid?` | Provenance: `StatutoryReservationContract` or `VspContract` (append-only) |
| `deed_number` | `varchar` | Notary deed reference |
| `notary_office` / `notary_name` | `varchar` | **PROPOSED** metadata (LR-23, Q-03) |
| `deed_date` | `date` | |
| `registration_reference` / `publicity_reference` | `varchar?` | **PROPOSED** checklist pending Q-03 |
| `sale_price_dzd` | `numeric(18,2)` | Settlement total |
| `state` | `varchar(32)` | `Draft → Registered → Closed` |
| standard columns | | `created_by_user_id`, `created_at_utc`, `updated_at_utc`, `concurrency_stamp` |

### 2.2 `HandoverRecord`
The possession minute (`PV de prise de possession`) as its own record: `handover_date`, parties present, conformity-certificate reference (prerequisite — **PROPOSED**, LR-16/LR-23: no possession state before the conformity certificate is recorded; certificate type/issuer pending Q-03), condition notes, and file evidence (`MILESTONE_EVIDENCE`/`CONTRACT_ATTACHMENT` roles). Append-only: corrections are new records, never edits.

## 3. State machine & evidence chain (`PROPOSED — pending P2-03 sign-off`)

```
(Reservation ConvertedToSale | VSP Delivered-eligible)
   └─► FinalSaleDeed.Draft ──deed signed + registered──► Registered
            │                                              │
            └── voided (append-only)                        └─handover + conformity + balance──► Closed
```

- **Ownership-transfer state changes only on final payment + notarial deed evidence** (LR-05, Art. 31) — confirm the exact transfer events per unit kind (LR-05 question). The ERP never infers transfer from a status pick: `PropertyUnit` lifecycle closure (`Sold → Delivered`) is driven by the `Closed` evidence chain.
- **Sale-deed deadline** (LR-08, Art. 33): ≤ 3 months after provisional acceptance, against full payment — a `StatutoryDeadlineAlert` (P2-04 §6 pattern) computes the window from the recorded provisional-acceptance date and alerts; it draws **no legal conclusion** on breach. Confirm start event, period and consequences (LR-08).
- **Escrow release tail** (LR-04): `EscrowRelease` (P2-04 §5) fires against the closed deed + remainder payment; refunds/reversals use `RefundOrReversal` rows. Tax/receipt treatment of each flow stays open (Q-02).

## 4. Document linkage (P2-02)

Deed evidence (notarial deed, registration/publicity proofs, payment clearance, possession minute, conformity certificate — P2-03 §5) links as K-Min files: `CONTRACT_ATTACHMENT` for the deed, `RECEIPT_ATTACHMENT` for the final balance/clearance, `MILESTONE_EVIDENCE` for the possession minute and conformity evidence. Full file-read gates hold on every resolution path.

## 5. Permissions & audits (planned)

| Action | Gate |
| --- | --- |
| List/get deeds & handovers | project membership + `CanViewFinancials` for settlement fields + `customers.read` for identity evidence |
| Create/register deed | `sales.contracts.manage` + documented reason + evidence links |
| Record handover | `CanManageConstruction` (delivery/conformity domain) + conformity prerequisite |
| Close unit | manage gate + the full evidence chain present |

Audit events: `FINAL_SALE_DEED_CREATED`, `_REGISTERED`, `_DEADLINE_ALERT`, `HANDOVER_RECORDED`, `CONFORMITY_RECORDED`, `ESCROW_RELEASED`, `UNIT_LIFECYCLE_CLOSED`, plus `*_DENIED` events.

## 6. Planned test matrix

Domain: transfer-state gated on deed+payment evidence (LR-05), no possession before conformity (LR-16), deadline-window computation from provisional acceptance (LR-08), one-live-deed-per-unit uniqueness, append-only corrections. Application: gate order/audits; cross-module conversion provenance. PostgreSQL 18: FKs/CHECKs + Down/Up + DocumentLink FK usage. UI: bilingual deed/handover screens per P2-01b conventions. All `PLANNED` — encoded only after P2-03 sign-off.

## 7. Acceptance map

Automated coverage per §6 plus the manual acceptance checklist (Manual Verification Register); practitioner confirmation of LR-05/LR-08/LR-16/LR-23 and Q-02/Q-03 recorded in the Practitioner Sign-Off Register before any rule above leaves `PROPOSED`.
