# PROMO GEST — P2-03 Qualified Algerian Legal Review Package

**Document Role:** the reviewable request package for a **qualified Algerian legal/notarial practitioner** (notary or lawyer), covering the statutory rule matrix for Phases 2 contract workflows (statutory reservation, VSP, final sale). It contains the proposed rule matrix, structured questions, document/deadline checklists and an **empty** sign-off register. The Arabic operator copy is [P2-03-LEGAL-REVIEW-PACKAGE.ar.md](P2-03-LEGAL-REVIEW-PACKAGE.ar.md).
**Authority:** [PHASE-2-SCOPE-AND-SEQUENCE.md](PHASE-2-SCOPE-AND-SEQUENCE.md) (owner decision **D-016**, WP2, deliverable #4); source baseline: [ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md](ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md); lifecycle context: [MODULE-CATALOG.md](MODULE-CATALOG.md) Domain F; document evidence: [P2-02-DOCUMENT-LINK-ACCESS.md](P2-02-DOCUMENT-LINK-ACCESS.md).
**Evidence boundary — read first:**
- This package is **not legal, tax or accounting advice** and is **not a sign-off**. No practitioner signature, approval or date is recorded anywhere in this repository yet.
- **Every rule below is marked `PROPOSED — pending P2-03 sign-off`.** Per D-016 hard gate 1, no statutory rule may be encoded in code or seeded data before a qualified Algerian practitioner's signed review is recorded in the DECISION-LOG Practitioner Sign-Off Register.
- AI output does not and cannot constitute the professional review (owner decision, 3 December 2026: no AI-driven product functionality; AI is a development/test method only).
- The legal texts and their consolidated amendments always prevail over this summary.

---

## 1. How to use this package

1. The product owner sends this file (and the Arabic copy) to a qualified Algerian notary or lawyer, together with the transaction context of the promotion project(s) concerned.
2. The practitioner answers the matrix (section 3) and the structured questions (section 4), confirms the document/deadline checklists (sections 5–6), and returns a **signed review memo**.
3. The signed memo is filed as evidence; its particulars are entered — row by row — into the sign-off register (section 7) and the DECISION-LOG Practitioner Sign-Off Register. Only then do the corresponding `PROPOSED` rules become eligible for encoding (WP4).
4. Rules the practitioner rejects or amends are re-designed before any encoding. Rules not yet reviewed stay unencoded.

The review memo should state, for every rule it decides: the rule, the source provision against the **current consolidated text**, the effective date, the transaction category it applies to, and any test cases or limits.

## 2. Scope of the requested review

| Contract-era record | Legal nature | Reviewed in this package |
| --- | --- | --- |
| Internal unit hold (`ProjectSalesReservation`) | Operational hold only — **not** a statutory contract | ✅ boundary confirmation (LR-01) |
| Statutory reservation contract | Law 11-04 Art. 27/31/32/33; FGCMPI escrow | ✅ LR-02 … LR-08 |
| VSP (*vente sur plan*) contract | Law 11-04 Art. 28–30, 34–39; Decree 13-431 | ✅ LR-09 … LR-19 |
| Completed sale / *acte notarié* + handover | Law 11-04 Art. 25/33/34 | ✅ LR-23 |
| Cross-cutting (escrow vs cash, tax trigger, co-buyers/cession) | — | ✅ LR-20 … LR-22 |

## 3. Proposed rule matrix — `PROPOSED — pending P2-03 sign-off`

| ID | Topic | Source provision (as recorded in the domain baseline) | Proposed software rule | Question to the practitioner |
| --- | --- | --- | --- | --- |
| LR-01 | Four record types stay distinct | Law 11-04 generally; FGCMPI FAQ | Internal hold ≠ statutory reservation ≠ VSP ≠ *acte notarié*; four separate entities/lifecycles; a hold never implies a statutory contract | Confirm this separation is legally accurate and complete |
| LR-02 | Statutory reservation formation & content | Law 11-04 Art. 27 | Record contract, notarized document reference, escrow account/reference, advance amount as distinct facts | Which formalities/content does a valid statutory reservation contract require in practice? |
| LR-03 | Reservation advance cap | FGCMPI official FAQ (≤ 20% of sale price) | Store the advance and its cap as a recorded rule; flag over-cap attempts for refusal | Is the 20% cap current, and does it bind the promoter contractually or only operationally? |
| LR-04 | Escrow account in reserver's name; release at delivery | Law 11-04 Art. 27; FGCMPI FAQ | Escrowed advance is never promoter free cash; release event recorded separately against delivery + remainder payment | Confirm release conditions and what evidence the ERP must store for each release |
| LR-05 | Ownership transfer & notarial deed | Law 11-04 Art. 31 | Ownership-transfer state changes only on final payment + notarial deed evidence | Confirm the exact event(s) that legally transfer ownership for reserved and for VSP units |
| LR-06 | Cancellation on reserver's request | Law 11-04 Art. 32 (15% retention of the advance) | Record termination ground "buyer request", retention computed from the recorded rule (15% — pending confirmation) | Confirm the 15% retention: basis, calculation (of what exactly), and any exceptions/notice form |
| LR-07 | Promoter termination for non-performance | Law 11-04 Art. 32 (two formal notices via judicial officer, one month each, no response) | Notices stored as append-only events with service evidence; termination only after the second notice period expires unanswered | Confirm the notice procedure, timing, and what counts as "served" and "no response" |
| LR-08 | Sale-deed deadline | Law 11-04 Art. 33 (no later than 3 months after provisional acceptance, against full payment) | Deadline computed from the recorded provisional-acceptance date; alert event; no automatic legal conclusion | Confirm start event, the 3-month period, and consequences of missing it |
| LR-09 | VSP form and authenticity | Law 11-04 Art. 25, 28, 34 | VSP in authentic form + registration/publicity metadata; contradictory possession minute at the same notary office | Confirm the authentic-form and publicity formalities to record |
| LR-10 | Mandatory VSP/reservation contents | Law 11-04 Art. 30 (land origin, land-title number where applicable, subdivision permit, development/viability certificate, building-permit date/number) | Required-attribute checklist enforced before signature status | Confirm the current mandatory content list and which are project-level vs contract-level |
| LR-11 | Who may conclude reservation/VSP | Law 11-04 Art. 29 | Promoter eligibility metadata (statutory conditions) required before contract creation | Which statutory conditions must the ERP evidence about the promoter? |
| LR-12 | Instalment form mandate | Law 11-04 Art. 35 | Any agreement requiring instalments before completion must use VSP form (or the statutory reservation); other forms refused | Confirm scope of the nullity rule and its exceptions |
| LR-13 | VSP eligibility vs declared construction loans | Law 11-04 Art. 36 | **Not encoded as a generic rule.** The ERP records the promoter's declared financing facts and requires this review's interpretation before treating VSP as available | How does Art. 36 apply to a promoter's disclosed construction-finance facilities? (see Q-05) |
| LR-14 | Price composition & works-linked schedule | Law 11-04 Art. 37; Decree 13-431 Art. 3 (20% signature / 15% foundations / 35% major works / 25% all trades / 5% possession minute) | Versioned immutable schedule keyed to construction-stage triggers; rounding reconciles to 100% | Confirm the five triggers and whether contract-specific deviations are lawful |
| LR-15 | Price revision | Law 11-04 Art. 38 (formula on cost components + official indices; stated maximum 20% over initial planned price; exceptional circumstances) | Revision only via explicit amendment with recorded formula/indices; cap flagged; no silent recalculation | Confirm the cap, the index sources, and the exceptional-circumstances test (see Q-07) |
| LR-16 | Possession & conformity | Law 11-04 Art. 39 | No possession state before the conformity certificate is recorded | Confirm the certificate type/issuer to store |
| LR-17 | Promotion guarantee / FGCMPI affiliation | Law 11-04 Art. 42 read with Art. 54–55 | Guarantee issuer, reference, coverage, validity kept as controlled prerequisites before signature is enabled | Confirm required guarantee/insurance evidence and renewal/continuity rules |
| LR-18 | No VSP collection before signature/due | Law 11-04 Art. 42 | No receipt can be requested/recorded against a VSP tranche before contract signature and due trigger; reservation-advance path stays separate | Confirm and identify any exceptions (deposits, guarantees) |
| LR-19 | Late-delivery penalty | Decree 13-431 Art. 4–6 (formula in contract; delay established by judicial officer; penalty ≤ 10% of sale price, deducted from the balance) | Store the contract's own formula and verified inputs; judicial-officer evidence required; never a hard-coded generic formula | Confirm the cap mechanics and what evidence establishes the delay |
| LR-20 | Statutory deadlines & events register | Art. 32/33; Decree 13-431 | Deadlines/notices/acceptances stored as dated events (section 6) with alerts; no automatic legal determination | Confirm the complete deadline list the ERP must track |
| LR-21 | Co-buyers, representatives, transfers | Law 11-04 framework; contract practice | Buyer shares totaling 100%; `PartyRepresentative` authority docs; *cession* / *résiliation* as append-only amendments | Confirm required formalities for cession, novation, rescission and damages (see Q-08) |
| LR-22 | Escrow ≠ promoter cash; tax treatment open | FGCMPI FAQ; Finance Law 2025 Art. 59 (CTCA Art. 14 — VAT trigger on partial/total collection) | Escrow deposits tracked separately from promoter receipts; **no VAT rule encoded** | Does an escrowed advance create a VAT event before release? (see Q-01) |
| LR-23 | Final sale / *acte notarié* + handover | Law 11-04 Art. 25, 33, 34 | Notarial-deed metadata (office, deed ref/date, registration/publicity refs) + *PV de prise de possession* + conformity prerequisites; unit lifecycle closes on evidence, not on a status pick | Confirm the registration/publicity checklist and possession-minute practice |

## 4. Structured questions (open professional-review items)

These are the items the engineering baseline deliberately left un-encoded ([ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md](ALGERIAN-REAL-ESTATE-LEGAL-DOMAIN.md) §11). Please answer with the provision, effective date and limits.

| ID | Question |
| --- | --- |
| Q-01 | Does a reservation advance held by FGCMPI create a VAT (or other tax) event **before** its release to the promoter? |
| Q-02 | What is the exact tax base and invoice/receipt treatment for each flow: reservation advance, VSP tranche, final balance, penalty deduction, refund? |
| Q-03 | Provide/confirm the notarial document, registration and publicity checklists for: statutory reservation, VSP, *acte notarié*, and the possession minute. |
| Q-04 | How do price revision (Art. 38), force majeure and late-delivery penalties interact in typical clauses, and what facts must the system retain to support each? |
| Q-05 | How does Art. 36 apply to declared construction-finance facilities? Does any bank relationship bar VSP, or only declared loans intended to finance the construction? |
| Q-06 | What guarantee coverage, certificate references and renewal/continuity rules apply under Art. 54–55 for a project sold before completion? |
| Q-07 | Which official price indices are acceptable for Art. 38 revision formulas, and how is the "exceptional/unforeseeable circumstances" test evidenced? |
| Q-08 | What are the formal requirements for buyer-requested modifications (TMA), assignment/cession, novation, rescission and damages? |
| Q-09 | What current rules restrict bank financing / construction finance for promoter sales, and which must the ERP flag? |
| Q-10 | What stamp-duty and cash-payment rules apply per payment channel (cash, bank, cheque, FGCMPI account)? |
| Q-11 | *(Scope boundary)* Confirm that the ERP's internal hold may never be presented as a statutory contract, and identify any consumer-facing wording risks. |
| Q-12 | What is the recommended review cadence and the trigger events (law amendment, Finance Law, FGCMPI rule change) that should force re-review? |

## 5. Document & evidence checklist (per instrument)

Please confirm which documents must exist and be linked (the ERP will store them as K-Min files with SHA-256 integrity, linked per [P2-02-DOCUMENT-LINK-ACCESS.md](P2-02-DOCUMENT-LINK-ACCESS.md)):

- **Statutory reservation:** signed contract (model), identity documents of the reserver, unit/land references, FGCMPI account opening/escrow proof, notices served (judicial officer), termination/retention evidence, release evidence.
- **VSP:** authentic contract, land origin & title number, subdivision permit, development/viability certificate, building permit (date/number), guarantee/insurance certificate (Art. 42/54–55), Art. 36 eligibility review memo, price composition & schedule, version amendments, milestone acceptance evidence, conformity certificate, possession minute.
- **Final sale / *acte notarié*:** notarial deed (office, reference, date), registration/publicity references, payment clearance evidence, possession minute, conformity certificate.

## 6. Deadlines & statutory events the ERP will track (`PROPOSED`)

| Event | Deadline / rule | Source |
| --- | --- | --- |
| Sale deed after provisional acceptance | ≤ 3 months | Law 11-04 Art. 33 |
| Promoter-initiated termination notices | 2 × 1 month, judicial officer | Law 11-04 Art. 32 |
| Buyer-requested termination | 15% retention of advance (pending confirmation) | Law 11-04 Art. 32 |
| VSP payment triggers | 20/15/35/25/5 by construction stage | Decree 13-431 Art. 3 |
| Late-delivery penalty | per contract formula; ≤ 10% of price | Decree 13-431 Art. 4–6 |
| Price revision | per contract formula; stated cap 20% | Law 11-04 Art. 38; Decree Art. 7 |
| Possession | only after conformity certificate | Law 11-04 Art. 39 |

## 7. Sign-off register (template — **no entries yet**)

> **This register is empty on purpose.** An entry exists only when the practitioner's **signed** review memo is filed as evidence. Never infer, generate or approximate an approval, signature or date.

| Rule ID | Decision (Approved / Amended / Rejected / Needs-info) | Reviewer name | Qualification (notary / lawyer / other) | Source provision + consolidated-text date | Transaction category | Test cases reviewed | Sign-off date | Next review date | Signed memo location |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| _(none yet)_ | | | | | | | | | |

## 8. Sources (as recorded in the domain baseline)

1. Law No. 11-04 of 17 Feb 2011 (JO No. 14, 6 Mar 2011), Art. 25–39, 42, 54–55 — https://www.joradp.dz/FTP/jo-francais/2011/F2011014.pdf
2. Executive Decree No. 13-431 of 18 Dec 2013 (contract models, VSP schedule, penalties) — https://e-agrement-pi.mhuv.gov.dz/Documents/reglementation/decrets/Dcretexcutifn_13_431.pdf
3. FGCMPI official FAQ (reservation vs VSP; advance cap; escrow) — https://www.fgcmpi.org.dz/Faq
4. Law No. 24-08 (Finance Law 2025), Art. 59 amending CTCA Art. 14 — https://www.joradp.dz/FTP/JO-FRANCAIS/2024/F2024084.pdf
5. Law No. 25-17 (Finance Law 2026), Art. 53 amending CTCA Art. 23 — https://www.joradp.dz/FTP/jo-arabe/2025/A2025088.pdf
6. DGI VAT guidance (19% normal / 9% reduced) — https://www.mfdgi.gov.dz/fr/professionnels/services-pro/regime-reel/la-taxe-sur-la-valeur-ajoutee

## 9. After sign-off

Signed memo → register entries + DECISION-LOG Practitioner Sign-Off Register → rules leave `PROPOSED` state one by one → WP4 encoding begins for exactly the approved rules (P2-04/05/06), each still behind the repository's normal gates (CI green is not acceptance; no production deployment implied).
