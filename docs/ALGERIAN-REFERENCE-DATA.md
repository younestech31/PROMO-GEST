# Algerian administrative reference data

**Current legal baseline checked:** 17 November 2026  
**Purpose:** authoritative reference for Wilaya codes in organization and project records  
**Status:** 69 bilingual Wilaya records are server-owned and exposed by `GET /api/reference/administrative-units`; setup, organization-profile and project selectors consume that endpoint (PR #59). By owner decision on 29 November 2026, the 1,541-commune catalogue (P1-02) is withdrawn from PROMO-GEST scope. Municipality remains free text; no capture, packaging, import, seed, migration, API activation or serving is authorized under that task.

## 1. Legal source and implementation decision

The official Journal of the Republic of Algeria, issue 40 dated 3 June 2026, publishes Presidential Decree No. 26-206 of 25 May 2026. Article 1 completes the list of Wilaya names and seats with the new Wilayas numbered 59–69. The decree cites Law No. 26-06 of 4 April 2026, which amends the territorial division law.

Official primary sources:

- Arabic Journal officiel, No. 40 (3 June 2026), Decree 26-206, Article 1: https://www.joradp.dz/FTP/jo-arabe/2026/A2026040.pdf
- French Journal officiel, No. 40 (3 June 2026), Decree 26-206, Article 1: https://www.joradp.dz/FTP/jo-francais/2026/F2026040.pdf

The official text lists the following new Wilayas:

| Code | Arabic official name | French official name |
|---:|---|---|
| 59 | أفلو | Aflou |
| 60 | بريكة | Barika |
| 61 | القنطرة | El Kantara |
| 62 | بئر العاتر | Bir El Ater |
| 63 | العريشة | El Aricha |
| 64 | قصر الشلالة | Ksar Chellala |
| 65 | عين وسارة | Aïn Oussera |
| 66 | مسعد | Messaad |
| 67 | قصر البخاري | Ksar El Boukhari |
| 68 | بوسعادة | Bou Saâda |
| 69 | الأبيض سيدي الشيخ | El Abiodh Sidi Cheikh |

## 2. Transitional administration

Decree 26-208 (26 May 2026) provides for the division of assets and liabilities between mother Wilayas and new Wilayas. Its Article 2 sets a deadline of **31 December 2026** for the relevant property/asset operations and the end of fiscal year 2026 for financial operations.

Product implications:
- Accept the new legal codes and names in records from the current legal baseline.
- Do not infer that every commune, address, administrative office, tax office, title registry or permit authority has completed its transfer merely because a new Wilaya code exists.
- Do not rewrite historical records or automatically change existing project locations during the transitional period.
- Preserve the code that was valid when the business record was created, and keep administrative-reference versions effective-dated when more detailed commune/authority data are introduced.

## 3. Current implementation in PROMO GEST

The current source branch adds the 11 new entries to `apps/local-web/src/utils/algerianFormat.ts`, updates the domain validator in `OrganizationSettings.IsValidAlgerianWilayaCode` to accept two-digit codes 01–69, updates project-domain validation and preview/setup validators, and adds regression tests for code 69 and rejection of code 70.

This change is code/data only. It does not require a database schema migration: the existing Wilaya code column already stores two-digit values and the name field can store the bilingual display string.

## 4. Known limitations and next data-design step

The application stores a Wilaya code and preserves the bilingual display string in organization/project records. The server-owned `AlgerianAdministrativeReference` resolves the canonical bilingual name and validates code/name consistency. `GET /api/reference/administrative-units` publishes the versioned 69-Wilaya catalogue; PR #59 makes first-run setup, organization-profile editing and project create/update forms consume the endpoint and submit the canonical server-provided name. The commune/municipality field remains free text because no verified 1,541-commune catalogue is loaded.

The current project form also accepts municipality as free text. There is no complete, versioned, authoritative code-to-commune mapping in the repository. Therefore:
- Do not describe the current location model as a complete Algerian administrative reference database.
- The proposed 1,541-commune catalogue and effective-dated parent relationships are retained here as historical design context only. P1-02 was withdrawn by the owner on 29 November 2026; no further reference-data slice, capture, packaging, import, seed, migration, API activation or serving is in the approved product scope. Reconsideration requires a separate new owner decision and task.
- Current setup, organization and project forms continue to use the public 69-Wilaya catalogue; municipality remains a free-text field. Do not add a commune dropdown or import path under the withdrawn P1-02 scope.
- Historical project addresses must remain preserved as entered; canonical location references should be additive and support migration/reconciliation.

## 5. Change control

Any later changes to Wilaya or commune names/codes require:
1. An official primary source or a validated government reference dataset.
2. Arabic and French labels reviewed together.
3. A version/effective-date note.
4. Domain, API, frontend, preview and integration regression tests.
5. A decision on how existing installations receive the reference-data update without silently changing saved business records.


## 6. Commune register source and code semantics

Law 26-06 (JO No. 25, 5 April 2026) establishes the national total of 69 Wilayas and 1,541 communes. Decree 26-206 (JO No. 40, 3 June 2026) identifies the new Wilaya names and seats. For the amended commune register, use the interministerial order dated 5 May 2026 and published in **JO No. 58 on 12 August 2026**: [official French edition](https://www.joradp.dz/FTP/JO-FRANCAIS/2026/F2026058.pdf) · [official Arabic edition](https://www.joradp.dz/FTP/jo-arabe/2026/A2026058.pdf).

The JO58 annex has separate `COMMUNES`, `NUMEROS DE CODE`, and `SIEGES` columns. The four-digit register code and administrative seat are not interchangeable. For example, the extracted text lists `Abdelkader Azil` as commune code `6003` with seat `Layadate`, and `Oued M’Zi` as code `5911` with seat `Madna El Grada`. The relevant JO58 annex screenshots returned `Cache miss`; these examples remain text-extraction observations pending visual page verification and qualified review.

Do not substitute a public repository's row ID, `code_commune`, ONS/geographic identifier, OSM relation ID, or postal code for the official four-digit commune-register code. Postal identifiers may retain an older Wilaya prefix after a legal parent-Wilaya change. Keep the stable internal PROMO GEST UUID as the record identity, while each source-backed external code and its effective interval remain separate, versioned attributes.

No candidate GitHub dataset is currently approved as the canonical 1,541-row register. See the source-by-source findings in [REFERENCE-DATA-GOVERNANCE.md](REFERENCE-DATA-GOVERNANCE.md), section 8.4. The commune catalogue remains unimported until the complete row-level crosswalk, source-page visual checks, effective dates, and qualified review are accepted.



### Latest P1-01 evidence slices — 17 November 2026

- [PR #99](https://github.com/younestech31/PROMO-GEST/pull/99) adds a six-assertion territorial change ledger for locality/mechta transfers and a commune rename. These assertions do not establish four-digit register-code changes.
- [PR #100](https://github.com/younestech31/PROMO-GEST/pull/100) records the Decree 85-20 four-digit code rule and adds the initial eight-row code-lineage comparison for Chabet El Ameur, Chihani and Raml Souk. PR #103 adds three ONS 2008 rows, bringing the comparison to eleven unique assertions; ONS W./C. columns remain separate from derived candidates, the ONS 2021 cover/introduction date conflict remains open, and JO44/JO23 visual-review gaps remain outstanding.
- PRs #99/#100/#101/#102/#103 are documentation-only and merged; PR CI #804/#806/#808/#810/#813 and post-merge main CI #805/#807/#809/#811/#814 passed their required jobs. PR #103 adds three ONS 2008 bilingual W./C. cross-checks but no source-image or practitioner approval. Current audited main CI: [#814](https://github.com/younestech31/PROMO-GEST/actions/runs/44259516745), SHA `1c068dcaa1dc23c3ec3804abf903a10a8540dc76`. These evidence supplements do not approve a canonical code or complete the 1,541-row crosswalk.
- The current server-owned reference remains 69 Wilayas / legal baseline 1,541 communes / 0 commune rows loaded / `PendingOfficialVerification`. P1-01 remains In Progress / Pending and P1-02 remains Blocked.

## P1-01 legal review artifacts

The current source-chain findings, Chabet El Ameur discrepancy, JO58 scope correction, visual-review protocol and practitioner decision fields are collected in [P1-01 discrepancy and legal sign-off pack](reference-data/P1-01-DISCREPANCIES-FOR-SIGNOFF.md). An [illustrative legal provenance CSV template](reference-data/P1-01-LEGAL-PROVENANCE-TEMPLATE.csv) preserves sample source assertions only; it is not the canonical 1,541-row dataset and does not authorize import. The 69-Wilaya reference remains implemented; commune records remain unimported pending P1-01 closure.
