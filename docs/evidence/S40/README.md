# S40 — Bank statement formats and matching rules

**In progress — part (a) only.** See the [design](../../design/slices/S40-design.md) and [delegated rulings](../../decisions/ATH-CR-017-delegated-accounting-rulings.md).

The focused bank, receivables, release, opening and FX regression run passed 12 unit tests and 19 of 20 PostgreSQL tests. The USD statement fixture had a closing balance of 4,000 despite an opening of 5,000, a debit of 1,000 and a credit of 1,110. Corrected the fixture to 5,110; its isolated PostgreSQL rerun passed. The combined run was not repeated. M49 model drift: no changes.

Web: 120 tests passed; typecheck, generated-client consistency and production build passed. Lint: zero errors and the existing S21 unused-variable warning. Fresh PostgreSQL Chromium: S11 and S15 passed, including saving and using a mapped CSV format, resetting it and hiding the editor from the read-only entity.

MT940 and CAMT.053 are not implemented; suitable representative fixtures are needed. Matching rules, independent approval, charge/interest posting, reconciliation freeze, bank manual-journal restriction, and the full slice gate and visual review remain outstanding.
