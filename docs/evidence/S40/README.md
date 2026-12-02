# S40 — Bank statement formats and matching rules

**Engineering gate passed for `10628a5`; Owner acceptance pending.** See the [design](../../design/slices/S40-design.md), [delegated rulings](../../decisions/ATH-CR-017-delegated-accounting-rulings.md), and [Owner UAT script](UAT.md).

| Check | Captured output |
| --- | --- |
| [Full solution](full-solution.log), `dotnet test Orphac.Athera.sln` | `Passed! - Failed: 0, Passed: 147, Skipped: 0, Total: 147` unit; `Passed! - Failed: 0, Passed: 238, Skipped: 0, Total: 238` PostgreSQL |
| Focused banking PostgreSQL (`S40_PG\|S11_API_01`) | `Passed! - Failed: 0, Passed: 6, Skipped: 0, Total: 6` |
| S38 PostgreSQL rerun on S40 (`S09\|S10\|S14\|S38`) | `Passed! - Failed: 0, Passed: 39, Skipped: 0, Total: 39` |
| Full web suite | `Test Files 34 passed (34)`; `Tests 123 passed (123)` |
| Typecheck and generated-client consistency | `tsc --noEmit` and the regenerated declaration diff exited 0 |
| Lint | `✖ 1 problem (0 errors, 1 warning)` — existing S21 `lockAp` |
| Production web build | `✓ Compiled successfully in 2.1s`; exited 0 |
| EF model drift | `No changes have been made to the model since the last migration.` |
| Chromium on fresh PostgreSQL | `PostgreSQL migrations applied successfully.` · `1 skipped`, `53 passed (4.2m)` |

The first full Chromium run exposed four older fixtures submitting manual journals against bank account 1110. The S04/S19, S33, S34, and S37 specs now use appropriate non-bank accounts, without weakening the posting guard. The green run used an isolated database and ports 5259/3259. The opt-in development console was skipped as expected.

The full solution rerun uses fresh PostgreSQL test databases. The S11 round-trip assertion now counts the additional forced-RLS relations; the S18 fixture seeds initial capital through the opening-balance posting kernel rather than a prohibited manual bank journal, and retains the separate closed-period rejection check.

Visually reviewed: [desktop pending approval](bank-entry-pending-desktop.png) and [390px reconciled and frozen statement](bank-statement-frozen-mobile.png).

MT940 and CAMT.053 remain deferred pending representative fixtures and variant acceptance criteria. S41 provider connectivity remains gated.
