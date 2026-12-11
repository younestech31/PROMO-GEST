# PROMO GEST — Phase 2 Scope, Sequence and Delivery Control

**Document Role:** Executable scope, dependency order, document deliverables and gate control for Phase 2 (Contracts, Legal Deeds and K-Min), under the product-owner decision recorded as **D-016** (11 December 2026).
**Authority:** [DECISION-LOG.md](DECISION-LOG.md) — owner decision D-016 (Phase 1 frozen; Phase 2 delivery authorized). Scope inputs: [MASTER-ROADMAP.md](MASTER-ROADMAP.md) phase table, [MODULE-CATALOG.md](MODULE-CATALOG.md) Domains F/G/K, [ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md](ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md), [REQUIREMENT-TRACEABILITY.md](REQUIREMENT-TRACEABILITY.md) REQ-F/G/H/K rows.
**Status vocabulary:** the six-state taxonomy of [MASTER-BLUEPRINT.md](MASTER-BLUEPRINT.md) applies to every implementation claim in this document.
**Evidence boundary:** this document is planning and design control only. It does not close any Phase 1 task, does not authorize production deployment or release, and does not encode or approve any statutory rule.

---

## 1. Owner decision D-016 — what changed and what did not

### 1.1 What changed (11 December 2026)

- **Phase 1 is frozen.** No further Phase 1 development, evidence-collection or acceptance work is authorized until the owner reactivates it. The phase is administratively suspended, not completed.
- **Phase 2 delivery is authorized.** Documentation, design and implementation of P2-01 through P2-06 may proceed under the repository's normal branch/PR/CI discipline.

### 1.2 What did NOT change

| Boundary | Status |
| --- | --- |
| P2-03 qualified Algerian legal/notarial sign-off before encoding statutory rules | **Hard gate — unchanged** |
| Owner decision of 3 December 2026 — no AI-driven product functionality (AI allowed for development/testing only) | **Unchanged** |
| Six-state status taxonomy; CI green is not manual/institutional acceptance | **Unchanged** |
| New permissions (`contracts.manage`, `payments.manage`, …) require the SECURITY-AND-PERMISSIONS review and explicit seeding; no silent grants | **Unchanged** |
| Documentation baseline consistency across the nine canonical documents on every roadmap-affecting PR | **Unchanged** |
| No production deployment, organization-database migration or release authorization is implied | **Unchanged** |
| Phase 3A/3B/3C/4/5 remain gated | **Unchanged** |

### 1.3 Evidence boundary of the decision itself

D-016 is recorded from a product-owner instruction given in the working session of 11 December 2026. It is retained as an owner instruction, not represented as a signed instrument. It does not constitute practitioner legal review (G14 / P2-03) and does not upgrade any task verification state.

---

## 2. Phase 1 freeze record — deferred items and residual risks

Freezing is not completion. Every item below keeps its true recorded state. Nothing is marked Done. Reactivation of Phase 1 requires a new owner decision plus the evidence listed here.

| Item | Recorded state (unchanged) | Outstanding evidence | Risk if reactivated late |
| --- | --- | --- | --- |
| P1-11 phone normalization | In Review / Pending (`IMPLEMENTED_NOT_VERIFIED`) | Organization-DB preflight, disposable Up/Down/restore rehearsal, approved real migration | Data drift in `normalized_phone` between rehearsal and real migration |
| P1-14 Vite / AI Studio isolation | In Review / Blocked | Platform evidence: hostname, ingress, IAM invoker principals, Origin/port restrictions | Unknown preview exposure surface on the platform |
| P1-16 Linux install acceptance | Blocked / Blocked | Live Linux staging: Production env, 0640 config, loopback API, LAN audit IP, immutable audit log, one-time setup | Deployment procedure unproven on a real host |
| P1-25 backup freshness | In Review / Pending | Windows Task Scheduler install (06:00, SYSTEM), offsite delivery, deliberate-failure `LastTaskResult`, real restore | Backup routine unproven end-to-end |
| P1-36 HTTP security headers | In Review / Pending | Live HTTPS verification behind Caddy on Linux and Windows | Transport hardening unverified on a real host |
| P1-38 `__Host-` session cookies | In Review / Pending | Real HTTPS sign-in/out, session survival across restart, CSRF rejection, subdomain isolation | Session hardening unverified on a real host |
| P1-05 Phase 1 closure gate | Blocked / Not Started | All of the above + G14 practitioner review + G15 ratification recheck | Phase 1 cannot be declared complete |
| G14 legal/tax/accounting review | No review recorded | Qualified Algerian practitioner review | Unreviewed statutory assumptions in foundation work |

**Reactivation trigger:** a new owner decision naming which items resume, followed by the acceptance sessions in the order recorded in [P1-05-PHASE1-VERIFICATION-2026-12-04.md](P1-05-PHASE1-VERIFICATION-2026-12-04.md) §4.

---

## 3. Phase 2 task graph

Source: the six Phase 2 backlog records (Linear `YOU-24`/`YOU-26`/`YOU-27`/`YOU-31`/`YOU-32`/`YOU-35`, Notion equivalents in `planning/linear-roadmap-map.tsv`).

| Task | Title | Depends on | Legal gate |
| --- | --- | --- | --- |
| **P2-01** | K-Min lifecycle and metadata (update / soft-archive) | — | None |
| **P2-02** | `DocumentLink` and file-access isolation | P2-01 (metadata model) | None |
| **P2-03** | Qualified Algerian legal review approval for contracts | — (start immediately; longest lead time) | **This is the gate** |
| **P2-04** | Statutory reservation contract lifecycle | P2-02 (document evidence), P2-03 (rules) | Statutory rules encoded **only after** P2-03 |
| **P2-05** | VSP contracts and immutable `ContractVersion` | P2-02, P2-03 | Same |
| **P2-06** | Final sale (*acte notarié*) and handover record | P2-05 | Same |

```text
P2-01 ──► P2-02 ──► P2-04 (reservation)
   │        │  └──► P2-05 (VSP + ContractVersion) ──► P2-06 (final sale + handover)
   │        │
P2-03 ─────┴── statutory-rule sign-off gate for P2-04 / P2-05 / P2-06
```

**Parallelism:** P2-01/P2-02 (technical) and P2-03 (professional review) run in parallel from day one. P2-04/05/06 design work may proceed immediately with every statutory rule marked **PROPOSED — pending P2-03 sign-off**; only the encoding of those rules waits.

---

## 4. Phase 2 document deliverables

| # | Document | Covers | First batch |
| --- | --- | --- | --- |
| 1 | `PHASE-2-SCOPE-AND-SEQUENCE.md` (this file) | Scope, order, gates, residual risks | ✅ |
| 2 | `P2-01-KMIN-METADATA-LIFECYCLE.md` | StoredFile metadata model, category taxonomy, soft-archive lifecycle, audit, K-Min/K-Full boundary | ✅ |
| 3 | `P2-02-DOCUMENT-LINK-ACCESS.md` | `DocumentLink` entity, link targets, permission matrix, PII/KYC isolation | ✅ |
| 4 | `P2-03-LEGAL-REVIEW-PACKAGE.md` (+ Arabic operator copy) | Reviewable rule matrix, structured practitioner questions, sign-off register template | ✅ |
| 5 | `P2-04-STATUTORY-RESERVATION.md` | Reservation aggregate state machine, FGCMPI escrow advances, cancellation/expiry, separation from internal holds | ✅ (2nd batch, PR #372) |
| 6 | `P2-05-VSP-CONTRACT-VERSIONING.md` | Contract/`ContractVersion` immutability, version chain, co-buyer shares, cession/résiliation, price-revision deltas | ✅ (2nd batch, PR #372) |
| 7 | `P2-06-FINAL-SALE-HANDOVER.md` | Notarial-deed metadata, registration/publicity references, handover evidence, unit lifecycle closure | ✅ (2nd batch, PR #372) |
| 8 | Cross-document sync | REQ-F/G/H/K rows in REQUIREMENT-TRACEABILITY, planned-schema section of DOMAIN-MODEL, MODULE-CATALOG Domain F/K, roadmap checkpoints | With each batch |

Every document that states a legal rule must mark it **PROPOSED — pending P2-03 sign-off** and cite the source instrument (Law 11-04, Decree 13-431, Finance Laws 2025/2026, FGCMPI rules) as recorded in [ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md](ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md).

---

## 5. Authorized work packages

| WP | Scope | Gate to start | Gate to finish |
| --- | --- | --- | --- |
| WP1 | P2-01/P2-02 design docs → implementation slices (metadata update, soft-archive, `DocumentLink`, access isolation) with PG18 integration and permission tests | None — start now | Automated verification + manual acceptance checklist; capability state honestly recorded |
| WP2 | P2-03 legal review package → send to qualified Algerian legal/notarial practitioner → record sign-off | None — start now | Signed review recorded in the DECISION-LOG Practitioner Sign-Off Register |
| WP3 | P2-04/05/06 design docs (entities, state machines, proposed schema), statutory rules marked PROPOSED | None — start now | Owner + (where touched) practitioner review of the rule matrix |
| WP4 | Implementation of P2-04/05/06 statutory workflows | **P2-03 sign-off recorded** for the rules being encoded | Automated verification + acceptance; no production claims |

---

## 6. Hard gates that survive D-016

1. **P2-03 statutory-rule gate:** no statutory rule (reservation validity, VSP prerequisites, cancellation retention, escrow treatment, VAT/tax events, notarial finality) is encoded in code or seeded data before qualified Algerian legal/notarial sign-off is recorded. Structural work (tables, state containers, document links) may be prepared in advance with rules left unencoded.
2. **No AI-driven product functionality** (owner decision, 3 December 2026): AI remains a development/test method only.
3. **Permission discipline:** `contracts.manage`, `payments.manage` and any new permission follow the SECURITY-AND-PERMISSIONS classification/seeding review; planned permissions stay unseeded until their module ships.
4. **Evidence discipline:** six-state taxonomy; CI is not manual/institutional acceptance; no invented approvals, dates or signatures; historical checkpoints stay historical.
5. **Baseline consistency:** every roadmap-affecting PR keeps the nine canonical documents synchronized (`scripts/validate-doc-baseline.py`).
6. **Local-first boundary:** no customer/business data to cloud; no production deployment implied by any Phase 2 milestone.

---

## 7. Phase 2 exit criteria

Phase 2 is complete only when **all** of the following hold:

1. P2-01 through P2-06 are Done / Verified with repository evidence and their acceptance sessions recorded.
2. The P2-03 practitioner sign-off is recorded in the DECISION-LOG Practitioner Sign-Off Register for every encoded statutory rule.
3. K-Min metadata/soft-archive and `DocumentLink` pass PostgreSQL 18 integration tests, permission-isolation tests (including customer-identity PII isolation) and frontend suites.
4. `ContractVersion` immutability, the version chain and co-buyer share totals are proven by tests (100% share constraint, append-only amendments).
5. Acceptance runs with fictitious customer/project data on the local ASP.NET Core + PostgreSQL runtime (per ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md §10 step 8).
6. Cross-document synchronization (traceability, domain model, module catalog, roadmap) is merged and the documentation baseline is consistent.

Only then may the owner consider Phase 3A entry — by explicit decision, never automatically.
