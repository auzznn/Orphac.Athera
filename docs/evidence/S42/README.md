# S42 — Owner acceptance dossier (unsigned)

**Owner acceptance: pending. Production rollout: not authorized.** Engineering verification is not accounting-policy attestation or permission to process live data. Use the [cross-feature Owner UAT script](uat-script.md) and [S42 design and thresholds](../../design/slices/S42-design.md).

## Slice status

Prior results are from [WORKSTREAM-STATE](../../implementation/WORKSTREAM-STATE.md); they are not new Owner approvals or a new performance claim.

| Slice | Engineering / release status | PO acceptance |
|---|---|---|
| [S00](../S00/README.md) | PASS | PENDING |
| [S01](../S01/README.md) | PASS | PENDING |
| [S02](../S02/README.md) | PASS | PENDING |
| [S03](../S03/README.md) | PASS | PENDING |
| [S04](../S04/README.md) | PASS | PENDING |
| [S05](../S05/README.md) | PASS | PENDING |
| [S06](../S06/README.md) | PASS | PENDING |
| [S07](../S07/README.md) | PASS | PENDING |
| [S08](../S08/README.md) | PASS | PENDING |
| [S09](../S09/README.md) | PASS | PENDING |
| [S10](../S10/README.md) | PASS | PENDING |
| [S11](../S11/README.md) | PASS | PENDING |
| [S12](../S12/README.md) | PASS | PENDING |
| [S13](../S13/README.md) | PASS | PENDING |
| [S14](../S14/README.md) | PASS | PENDING |
| [S15](../S15/README.md) | PASS | PENDING |
| [S16](../S16/README.md) | PASS | PENDING |
| [S17](../S17/README.md) | PASS | PENDING |
| [S18](../S18/README.md) | Automated checks PASS; release blocked | PENDING |
| [S19](../S19/README.md) | PASS (focused; full suites then not clean) | PENDING |
| [S20](../S20/README.md) | PASS | PENDING |
| [S21](../S21/README.md) | PASS | PENDING |
| [S22](../S22/README.md) | PASS (Stage 1 gate; not production go-live) | PENDING |
| [S23](../S23/README.md) | PASS (T3) | PENDING |
| [S24](../S24/README.md) | PASS (T1) | PENDING |
| [S25](../S25/README.md) | PASS (T1) | PENDING |
| [S26](../S26/README.md) | PASS (T2) | PENDING |
| [S27](../S27/README.md) | PASS (Stage 2 gate) | PENDING |
| [S28](../S28/README.md) | PASS (T1) | PENDING |
| [S29](../S29/README.md) | PASS (T1) | PENDING |
| [S30](../S30/README.md) | PASS (Stage 3 gate) | PENDING |
| [S31](../S31/README.md) | PASS (T1 and Stage 4 gate) | PENDING |
| [S32](../S32/README.md) | PASS (T1 and Stage 4 gate) | PENDING |
| [S33](../S33/README.md) | PASS (T1 and Stage 5 gate) | PENDING |
| [S34](../S34/README.md) | PASS (T2 and Stage 5 gate) | PENDING |
| [S35](../S35/README.md) | PASS (focused T3) | PENDING |
| [S36](../S36/README.md) | PASS (focused T3) | PENDING |
| [S37](../S37/README.md) | PASS (Stage 6 gate) | PENDING |
| [S38](../S38/README.md) | PASS (full slice gate) | PENDING |
| S39 | Excluded — signed filing-provider change request required | Not in scope |
| [S40](../S40/README.md) | PASS (full slice gate; PR #9 checks green at ec0c4c9) | PENDING |
| S41 | Excluded — signed bank-provider change request required | Not in scope |
| S42 | PASS (local full engineering gate; not production authorization) | PENDING |

## Open items and exclusions

- **OD-07:** tax-advisor review and attestation remain open. No tax rate, treatment, or filing status was decided by this gate. Filing remains manual.
- **S22 production go-live gate:** execute with approved opening books and tie-outs, tax review and AP match-policy review, and obtain Owner authorization before using real data. The Stage 1 engineering pass is not production go-live evidence.
- **Deferred scope:** [post-MVP roadmap](../../product/ATH-POST-MVP-SLICES-002.md) excludes non-accounting MES/APS, HR/payroll, POS, storefront, and AI assistant scope. Follow the signed scope and change-control process for anything not delivered.
- **MT940 / CAMT.053:** deferred pending representative statements and agreed format acceptance criteria; this gate uses CSV only.
- **S39 tax filing integration and S41 live bank connectivity:** explicitly excluded pending separate signed Owner change requests identifying each provider. Neither provider readiness nor automated filing is attested.

## Verification

- [S18-to-head upgrade excerpt](upgrade.log): two tenants, three entities, two functional currencies, six immutable historical journals, unchanged exact trial balance, and forced RLS verified as the runtime role.
- PostgreSQL cross-feature test: a USD intercompany transaction in two IDR-functional entities triggers FX revaluation before commercial close. Independent publication records the elimination, and the later adjustment-book journal leaves the commercial trial balance and published package unchanged. The tax period locks independently; a separately approved February bank-interest posting ties exactly to the frozen statement.
- The S42 Chromium scenario exercises the tax-lock-to-bank-freeze sequence. The full Chromium suite separately exercises the intercompany, consolidation and adjustment-book screens. The combined workflow is covered in PostgreSQL and documented as one Owner UAT script.
- [Gate excerpts](gate.log) include the fresh Chromium database and results. Visually reviewed [desktop tax lock](tax-lock-desktop.png) and [390px frozen statement](bank-freeze-390px.png); the locked period, frozen status, and exact statement balance are legible.
- [Performance baseline](performance.log): the final full run measured 40 reads at **55 ms p95** against a target below 2,000 ms, and 40 approval/posting decisions at **49 ms p95** against a target below 3,000 ms. Other samples measured read p95 of 1,152 and 1,543 ms. These are local synthetic samples, not a production SLA.

## Owner decision

Decision, exceptions, signer and date: **pending**. No signature has been entered.
