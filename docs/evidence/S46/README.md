# S46 — Operator plane and read-only directory

**Engineering verification passed in the uncommitted working tree; Product Owner acceptance pending.** See the [design](../../design/slices/S46-design.md), [operator-plane ADR](../../architecture/ATH-ADR-OPERATOR-001.md), [slice plan](../../product/ATH-OPERATOR-SLICES-004.md) and [Owner UAT script](UAT.md). No commit was created by the implementing agent.

| Check | Captured output |
| --- | --- |
| [.NET build](dotnet-build.log), `dotnet build Orphac.Athera.sln --no-restore` | Build succeeded, `0 Warning(s)`, `0 Error(s)` |
| [Targeted PostgreSQL integration tests](dotnet-test-targeted.log) | `Passed: 51`, `Failed: 0` |
| [Web typecheck](npm-typecheck.log), `npm --prefix apps/web run typecheck` | Passed |
| [Web lint](npm-lint.log), `npm --prefix apps/web run lint` | `0 errors`; one pre-existing warning in `e2e/s21-close-management.spec.ts` (`lockAp` unused) |
| [Web unit tests](npm-test.log), `npm --prefix apps/web run test` | `42` files passed, `212` tests passed, `0` failed; jsdom prints two existing “navigation not implemented” warnings |
| [Web production build](npm-build.log), `npm --prefix apps/web run build` | Passed; `/operator`, `/operator/partners/[tenantId]`, `/operator/users`, `/operator/users/[userId]` and `/operator/activity` are present |
| [Fresh-database Chromium run](e2e-fresh.log) | `2 passed`: `s46-operator-console.spec.ts` and the `s02-dev-console.spec.ts` regression |
| [Shell syntax](shell-bash-n.log), `bash -n` on the three edited dev scripts | Passed with no output |
| [Impeccable detector](impeccable-detect.json) over the operator UI and touched login page | Exit `0`, findings `[]` |
| [S46 re-run after CLI refusal change](dotnet-test-s46-rerun.log), `dotnet test --filter FullyQualifiedName~S46OperatorPlanePostgresTests` | `Passed: 9`, `Failed: 0`; the CLI test now asserts refusal of any existing account, no roster/audit writes, and the old password still signs in |
| [OpenAPI diff summary](openapi-diff-summary.txt) | 0 paths/operations/schemas removed; 5 operator paths and 13 schemas added; only `CurrentUserResponse` changed among existing schemas |

The exact targeted .NET filter is recorded at the top of [dotnet-test-targeted.log](dotnet-test-targeted.log):

```text
FullyQualifiedName~S46OperatorPlanePostgresTests|FullyQualifiedName~DevConsole|FullyQualifiedName~S01|FullyQualifiedName~S02|FullyQualifiedName~Auth
```

## What the tests prove

On real PostgreSQL with the real low-privilege roles:

- `/api/operator/*` is absent when disabled; enabling it without `ConnectionStrings:Operator` fails startup closed.
- Anonymous callers receive `401`; a stepped-up tenant administrator receives `403 operator_forbidden`; a password-only operator session receives `403 operator_mfa_required`; disabling the operator immediately denies further use.
- `/api/auth/me` reports `isOperator`, and a signed-in operator with TOTP can read the seeded partner, user and activity directories.
- Responses exercised in integration and browser tests do not contain password hashes, security stamps, protected session tickets, invitation token hashes or passkey state.
- With no actor or a non-operator actor, the `athera_operator` role reads zero rows through every operator policy. With an active operator actor it can read only the S46 allow-list. It cannot read `gl.journal_entries`; `rolbypassrls` is false.
- The table and column privilege sweep matches the implemented S46 allow-list exactly, including the column-only allow-lists for `identity.asp_net_users`, `identity.user_sessions` and `identity.user_invitations`.
- `athera_app` still sees only its own tenant rows and only its own operator row; an operator cannot be inserted into `identity.tenant_memberships`; `operator.audit_events` rejects update and delete; M57 down/up/up succeeds.
- CLI creation writes an active operator and an audit row with a null CLI actor; CLI disable marks the row disabled, writes the audit row and revokes live sessions.
- Browser coverage signs in a zero-workspace operator, completes password step-up and TOTP enrollment through the real profile UI, lands on `/operator`, reads partner list/detail, users/user detail and activity, and checks mobile horizontal overflow.

## Screenshots reviewed

- [Partner directory, desktop](operator-partners-desktop.png)
- [Partner directory, 390px mobile](operator-partners-mobile.png)
- [Partner detail, desktop](operator-partner-detail-desktop.png)
- [User directory, desktop](operator-users-desktop.png)
- [Activity, desktop](operator-activity-desktop.png)

No password, ticket, token, hash or passkey secret is visible in those screenshots.

## Iteration failures and fixes

The retained attempt logs show real failures before the final pass:

1. [First attempt](e2e-fresh-attempt1-port-conflict.log): the pre-existing local assistant already occupied the default port `5300`; the final run used alternate local ports `5210/3210/5310/5330` instead of killing an unrelated server.
2. [Second attempt](e2e-fresh-attempt2-stepup.log): TOTP enrollment correctly required password step-up first; the browser test now performs that user-visible step-up flow.
3. [Third attempt](e2e-fresh-attempt3-locator.log): strict text locators matched both tenant code and tenant name; the test now uses exact cell roles.
4. Mobile overflow attempts ([fourth](e2e-fresh-attempt4-mobile-overflow.log), [fifth](e2e-fresh-attempt5-mobile-overflow.log)): the visually hidden table-header label was absolutely positioned outside the horizontally clipped table container. The table headers now establish a positioning context, and the final mobile assertion passes.

## Not run / limits

- The full .NET solution test suite and full Chromium suite were not run; the required targeted backend filter and the two relevant browser specs were run instead.
- The session store accepts only the `mfa` authentication-method marker for operator routes; recovery-code sessions use `recovery` and are denied. The marker does not distinguish TOTP from passkey, both of which are accepted live second factors; this is documented in the ADR.
- Ponytail is not installed in this environment, so no Ponytail review command was run.
- Existing long-running development servers on ports `3200` and `5200` predated this verification and were left running. The verification servers on the alternate ports exited with the Playwright run.

## Database evidence

Fresh E2E database retained for inspection: `athera_e2e_20261207162349_9803`. Integration-test databases are disposable and named in the test infrastructure/log output.
