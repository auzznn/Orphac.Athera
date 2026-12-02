# S38 — Tax periods and statutory reports

## Scope and ownership

Tax owns approved configuration, independent statutory periods and reports. GL owns control-account posting enforcement. Billing, Payables and Returns keep their existing accounting recognition and correction timing and write immutable tax snapshots in their posting transactions. S38 does not infer tax applicability or set rates, treatments, recognition policy or statutory export formats. OD-07 remains open; filing stays manual. No export changes a filing or submission status.

## Configuration and periods

- Use the existing entity-scoped tax-code identity and decimal calculation. Users prepare a version with tax code/type, rate, dates, treatment, DPP ratio, active postable account, and required evidence type. Independent approval after recent authentication publishes it. Record maker, checker, reason, version and decision in audit/outbox. OD-07 advisor attestation is distinct from approval.
- M44 protects all active tax-code snapshots at the database layer, including unreferenced versions. Only OD-07 advisor-review metadata can change. M45 adds independent approval for new explicitly dated versions; PostgreSQL's `btree_gist` exclusion constraint rejects overlapping active date ranges. It will not choose a winner or silently rewrite older rows if an upgraded database already contains overlaps. Carry-forward of existing active rows preserves their IDs and does not constitute new approval or OD-07 attestation.
- Finalize a non-overlapping effective date interval at approval, serialized per entity/code. Do not edit referenced version rows. If replacing an open-ended version, record a separate, audited supersession boundary without mutating the old snapshot; reject a boundary that would invalidate any existing transaction reference. Select by explicit code and transaction date, never by guessing from the counterparty or item. Preserve the original version and amounts for linked corrections.
- Prepare and independently approve entity-specific statutory calendar ranges and lock/unlock requests; record reason and actor. Posting and locking must serialize on the same row. Neither commercial nor adjustment-book closes imply a tax-period close. New tax-period controls must not reclassify legacy transactions.
- Existing tax rules remain OD-07 unverified unless valid advisor attestation exists. Demo fixture configuration is clearly labeled sample — not tax advice. No production presets.
- Block standard manual journals against tax-purpose GL mappings and accounts mapped directly on tax codes in either accounting book, including at request validation and the deferred database gate. Preserve linked corrections of historical journals and leave bank restrictions to S40.

## Register, API and UX

Source PPN input and PPh withholding from posted AP determinations and PPN output from posted customer invoice/credit snapshots. Preserve source and journal links; corrections are signed and appear as separate rows. Show missing versus present evidence explicitly without deeming a document legally adequate. Paginate and export the same complete period-filtered register; keep decimal amounts exact and escape spreadsheet-control prefixes. Organize Finance tax screens into Configuration, Periods and Registers with a read-only mode and a separate independent approval action.

## Verification

Use PostgreSQL to check forced RLS, hostile tenant/entity selectors, independent approval, overlapping concurrent approvals, immobilized historical versions, close-versus-post races, control-account denial even via the runtime role, and register-to-posting reconciliation including credits. Cover preparation, approval, dates, evidence, read-only access, mobile layout and export in web and Chromium tests. OD-07 advisor verification and Product Owner acceptance remain separate gates.
