# Client language

## Glossary

- Use organization / organisasi for membership, legal entity / entitas hukum for the company whose books and permissions apply, and workspace / ruang kerja for where a person works with that entity.
- Keep supplier bill / tagihan pemasok distinct from customer invoice / faktur pelanggan.
- Distinguish a physical dock receipt from valued stock acceptance.
- Keep payment proposal, payment release, and bank reconciliation distinct. Call a simulated payment instruction a simulation.

## Copy rules

- Keep submitted / diajukan, approved / disetujui, and posted / diposting distinct. Write events in past tense and use sentence case.
- Describe a retry as queuing another attempt.
- Preserve NPWP, PPN, PPh, Faktur Pajak, SHA-256, debit/credit, and functional currency verbatim.
- Identify who must approve independently. Explain permanent locks before confirmation. Keep material, unfamiliar match reasons available rather than replacing them with a generic choice.

## Access and audit values

Permission, role-template, and audit codes remain unchanged as values. Their client-facing labels belong in `apps/web/src/lib/i18n/accessLabels.ts`; do not translate stored codes or submitted values.
