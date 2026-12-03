# S35 — Entity hierarchy and intercompany

Implementation: `725185ac7d4199d38171ae0f4787cdbe3f2de4a1` from `origin/work`. Product Owner acceptance and production rollout remain pending. [Design](../../design/slices/S35-design.md) · [Delegated rulings](../../decisions/ATH-CR-017-delegated-accounting-rulings.md#10-s35-intercompany-controls-and-s42-release-scope) · [Owner UAT script](UAT.md).

| Check | Result |
|---|---|
| Full .NET suite | [138 unit and 208 PostgreSQL integration tests passed](dotnet-suite.log), no skips. |
| Focused PostgreSQL tests | [4 passed](focused-postgres.log) using the non-owner runtime role for application calls. Covers second-side failure and rollback, bilateral authorization and step-up, concurrent replay, linked corrections, hierarchy and hostile selectors, forced RLS, matching and immutable approved PO/SO revisions, and the M40 migration round-trip. |
| EF and contract | [No pending EF model changes](ef-model-drift.log). [OpenAPI export and client generation](openapi-export.log); API contract check matched the committed generated definitions. |
| Web gate | [Contract, lint, typecheck and 104 Vitest tests](web-checks.log) and [production build](web-build.log). Lint retained an existing S21 E2E unused-variable warning. |
| Chromium, fresh local PostgreSQL | [3 passed](chromium.log) covering S35 bilateral prepare, independent step-up and posting, and the two existing S04/S19 Finance regressions. [Desktop](journal-pair-desktop.png) · [390px mobile](journal-pair-mobile.png). Full browser regression suite not run. |

The named Ponytail and Impeccable skills were not installed in this workspace. The fallback review checked transaction ownership, authorization, idempotency, domain boundaries, Finance terminology, control styling, and responsive layout directly against code, `PRODUCT.md`, `DESIGN.md`, and the captured browser states.

S36 owns consolidation, ownership percentages, translation and elimination. Reparenting is not included. PO/SO linkage does not move stock, calculate tax, post an invoice or settle a balance. Demo mappings are not production configuration; configure company-specific accounts, an aligned GL calendar and bilateral grants in each entity before authorized use. No new tax treatment or Owner signature is implied. S39 and S41 remain blocked and are excluded from the S42 release dossier until the respective provider change requests are signed.
