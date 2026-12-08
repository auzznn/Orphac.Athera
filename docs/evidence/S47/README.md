# S47 — Partner onboarding and lifecycle

**Engineering verification passed in the uncommitted working tree; Product Owner acceptance pending.** See the [design](../../design/slices/S47-design.md), [operator-plane ADR](../../architecture/ATH-ADR-OPERATOR-001.md), [slice plan](../../product/ATH-OPERATOR-SLICES-004.md) and [Owner UAT script](UAT.md). No commit was created by the implementing agent.

| Check | Captured output |
| --- | --- |
| [.NET build](dotnet-build.log), `dotnet build Orphac.Athera.sln --no-restore` | Build succeeded, `0 Warning(s)`, `0 Error(s)` |
| [Targeted PostgreSQL integration tests](dotnet-test-targeted.log) | `Passed: 59`, `Failed: 0` |
| [Web typecheck](npm-typecheck.log), `npm --prefix apps/web run typecheck` | Passed |
| [Web lint](npm-lint.log), `npm --prefix apps/web run lint` | `0 errors`; one pre-existing warning in `e2e/s21-close-management.spec.ts` (`lockAp` unused) |
| [Web unit tests](npm-test.log), `npm --prefix apps/web run test` | `43` files passed, `220` tests passed, `0` failed |
| [Web production build](npm-build.log), `npm --prefix apps/web run build` | Passed; `/operator/partners/new` and `/setup-account` are present |
| [Post-review targeted rerun](dotnet-test-s47-rerun.log), filter `FullyQualifiedName~S47\|FullyQualifiedName~S46` | `Passed: 20`, `Failed: 0` — covers the two concurrency fixes below |
| [Fresh-database Chromium run](e2e-fresh.log) | `3 passed` — `s47-partner-onboarding.spec.ts` plus the `s46-operator-console.spec.ts` and `s02-dev-console.spec.ts` regressions, against a freshly migrated disposable database |

The exact targeted .NET filter is recorded at the top of [dotnet-test-targeted.log](dotnet-test-targeted.log):

```text
FullyQualifiedName~S47|FullyQualifiedName~S46|FullyQualifiedName~S02|FullyQualifiedName~S01|FullyQualifiedName~DevConsole|FullyQualifiedName~Auth
```

This covers the seeder consumers because `DemoDataSeeder` now builds its baseline rows through the same shared `EntityBaseline` factory; the S47 happy-path test asserts the exact baseline row counts provisioned for a new partner (five approval policies, one `EXACT_QTY_OD01_SAFE` tolerance policy, one default match policy, one warehouse with four locations), and the DevConsole/S01/S02 tests exercise the seeded demo world end to end.

## Post-review concurrency hardening

Two races were fixed after review and are covered by three new tests:

1. **Token redemption claim**: `POST /api/auth/account-setup` now claims the token first with an atomic `UPDATE … WHERE token_hash = @hash AND used_at_utc IS NULL AND revoked_at_utc IS NULL AND expires_at_utc > @now RETURNING user_id, purpose` inside the transaction; zero rows is the uniform `setup_link_invalid`, and a rejected password rolls the claim back so the token stays usable. `AccountSetup_ParallelRedemptionsExactlyOneWins` fires five parallel redemptions of one token with different passwords: exactly one 204, the rest `setup_link_invalid`, exactly one `ACCOUNT_SETUP_COMPLETED` event, the winning password signs in. The redemption rate-limit key is now per source IP plus the fixed bucket (`account-setup:{ip}`) — the original key serialized redemptions globally, which contradicted the "key on IP + fixed bucket" decision; the race test factory relaxes only that limiter since the race under test is the database claim.
2. **Unique-violation mapping**: create-partner and add-admin catch `PostgresException` 23505 (direct or inside `DbUpdateException`) and map by constraint name — `IX_tenants_code`/`IX_legal_entities_tenant_id_code` → 409 `partner_code_taken`, `UserNameIndex` → 409 `admin_account_exists` — replacing the unhandled 500 a concurrent duplicate previously produced; the transaction rolls back so nothing persists. `CreatePartner_ParallelSameCodeExactlyOneWins` and `CreatePartner_ParallelSameAdminEmailExactlyOneWins` prove one 201, one 409 and exactly one persisted row for each race. Unique indexes `IX_tenants_code` and `IX_legal_entities_tenant_id_code` were confirmed pre-existing (plus the unique `UserNameIndex` on `NormalizedUserName`); no new index was needed in M58.

## E2E iteration notes (honest failure history)

The browser spec did not pass on the first attempt; the failures and fixes were:

1. A stale production `.next` build — Playwright serves `next start`, so the reverted `setup-account` page only took effect after a rebuild (the token-capture effect never hydrated from the stale bundle).
2. The step-up helper raced the dialog: it checked for the Close button with `count()` before the success state rendered, then re-submitted while the modal dialog still blocked the page. Fixed by waiting for the success Close button and for the dialog to hide.
3. The partner row navigation clicked a non-interactive cell; the detail link is labelled Lihat/View.
4. The pre-suspension probe was ordered after the suspend action — a test-logic error, not a product bug.
5. Mobile horizontal overflow: the new entity-table actions column `<th>` lacked the `relative` class every other operator table uses, so the absolutely positioned `sr-only` label escaped the horizontal scroll container's clipping and propagated to the document scroll width (verified by elimination probe: hiding the `sr-only` span removed the overflow). One-class fix in the detail page.
6. Port collisions with the operator's own dev servers — the fresh run uses alternate ports `3210/5210/5310/5330` throughout.

## What the tests prove

On real PostgreSQL with the real low-privilege roles:

- Creating a partner writes tenant (ACTIVE), legal entity (CUTOVER, IDR/ID/Asia/Jakarta), the shared non-tax baseline, commercial profile, a password-less admin account, membership, six ENTITY_ADMIN grants, a 72-hour SETUP token, an operator audit row `PARTNER_CREATED` and a tenant audit row `OPERATOR_PARTNER_CREATED` — all in one transaction. The token hash never appears in any response; the raw token appears once in `setupLink` as a URL fragment.
- The new admin redeems the link once through the anonymous `POST /api/auth/account-setup`, signs in, and sees exactly one workspace. A second redemption, a wrong token, an expired token and a token revoked by re-issue all produce the uniform `400 setup_link_invalid`. Redemption while signed in returns `409 session_conflict`; weak passwords return `400 invalid_password` with Identity's descriptions.
- Duplicate workspace code → `409 partner_code_taken`; an email that already has any account → `409 admin_account_exists`; validation failures → `400 validation_failed`; a forced mid-transaction failure leaves zero rows behind.
- Non-operator callers, a password-only operator session, a session stripped of its step-up proof, a missing CSRF header and a blank reason are all denied **with no side effects** — the tenant count is unchanged afterwards.
- Suspend flips the tenant to SUSPENDED and blocks the member's next business request while another tenant is unaffected; resume restores access with grants unchanged; no-op transitions return `changed:false` and write nothing; archived workspaces are refused with `409 partner_archived`.
- Profile upsert enforces optimistic concurrency (`409 concurrency_conflict` on a stale version) and validates the account owner is an active operator.
- Adding an entity admin is refused with `409 entity_has_admin` when an active `admin.manage` grant exists; two parallel add-admin calls serialize on the entity advisory lock so exactly one succeeds.
- The operator-stuffing trigger still prevents inserting a tenant membership for an operator; `athera_app` can select/mark-used a setup token only when `app.setup_token_hash` matches; the exact privilege sweep matches the implemented allow-list; M58 down/up/up succeeds.
- `--create-operator` no longer takes a password: it creates a password-less account and prints a one-time setup link; `--disable-operator` still revokes live sessions. `ATHERA_OPERATOR_PASSWORD` is removed everywhere.
- Browser coverage: the operator redeems their own setup link, signs in, completes MFA, fills the sectioned onboarding form, receives the one-time receipt, a second browser context redeems the link and signs in as the new admin, the operator suspends (admin blocked) and resumes (access restored). No token or link is visible in any screenshot.

## Exact implemented `athera_operator` write allow-list (S46 reads unchanged)

- INSERT: `platform.tenants`, `platform.legal_entities`, `identity.user_accounts`, `identity.tenant_memberships`, `identity.entity_access_grants`, `audit.audit_events`, `operator.audit_events`, the entity-baseline tables (approval policies, delivery tolerance policies, invoice match policies, warehouses, warehouse locations).
- INSERT column-only on `identity.asp_net_users` (`Id`, `UserName`, `NormalizedUserName`, `Email`, `NormalizedEmail`, `EmailConfirmed`, `SecurityStamp`, `ConcurrencyStamp`, `PhoneNumberConfirmed`, `TwoFactorEnabled`, `LockoutEnabled`, `AccessFailedCount`) — `PasswordHash` is never writable.
- UPDATE column-only on `platform.tenants` (`status`, `name`, `updated_at_utc`, `version`).
- `operator.workspace_profiles`: full row access through the active-operator policy; nothing for `athera_app`.
- `identity.account_setup_tokens`: operator INSERT, SELECT excluding `token_hash`, UPDATE of `revoked_at_utc` only; `athera_app` SELECT excluding nothing-but-matching-GUC rows and UPDATE of `used_at_utc` only.
- Every write policy is `WITH CHECK (operator.current_operator_is_active())`. The sweep test fails on anything extra.

## Finance/tax setup gap table (invariant 11 — nothing seeded)

A freshly onboarded entity starts in `CUTOVER` with no chart of accounts, fiscal periods, account mappings, finance configuration or tax codes. What the new partner can do today through existing screens/APIs:

| Configuration | Exists? | Path | What the first admin must do |
| --- | --- | --- | --- |
| Chart of accounts | Yes | Finance → chart of accounts tab (`POST …/finance/accounts`, needs `finance.config.manage`) | ENTITY_ADMIN does **not** carry finance permissions and cannot grant to themselves (`self_grant_forbidden`); they must invite a second user with the FINANCE_OFFICER template, who then configures the CoA. |
| Fiscal periods / fiscal years | Yes | Finance → periods and fiscal-year controls (`POST …/finance/periods`, fiscal-year endpoints) | Same finance-officer path. |
| Account mappings | Yes | Finance → mappings editor (`finance.config.manage`) | Same finance-officer path. |
| Tax codes | Yes | Finance → tax tab (`POST …/finance/tax-codes`, decision workflow with governance notes) | Same finance-officer path; tax decisions remain evidence-bound per invariant 11. |
| Opening balances / go-live | Yes | Opening endpoints exist; go-live is gated and audited | After configuration, the entity goes live through the existing opening flow. |

No product gap requires new build in S47: everything is reachable through existing screens once the admin invites a finance officer. The operator console never performs any of this configuration — it only provisions the empty, non-tax baseline.

## Screenshots reviewed

- [New-partner form, desktop](operator-new-partner-desktop.png)
- [One-time receipt with the link masked, desktop](operator-receipt-masked-desktop.png)
- [Partner detail after lifecycle actions, desktop](operator-partner-detail-s47-desktop.png)
- [Partner detail, 390px mobile](operator-partner-detail-s47-mobile.png)

The receipt screenshot was taken after replacing the link text with a mask in the page; no token or setup link is visible in any screenshot.

## Iteration failures and fixes

1. First integration runs failed with `42501 permission denied for schema approval` during baseline provisioning; the migration now grants schema USAGE for the baseline schemas.
2. `POST /api/operator/partners` then failed with `42501 permission denied for table asp_net_users` because the duplicate-account check referenced `NormalizedUserName`, which is not in the S46 SELECT allow-list. The check was rewritten to use `NormalizedEmail` only, which was already granted; the allow-list did not need a new column.
3. Two test-design faults (not product faults): re-signing an MFA-enrolled operator with password only, and assuming `/api/workspaces` blocks suspended tenants (the blocking lives in the business endpoints; the test now checks the admin overview endpoint).
4. First S47 browser attempt failed at operator sign-in because TOTP enrollment from the S46 spec made the password-only sign-in incomplete; the shared helper now completes the TOTP challenge with a locally cached sandbox secret, and the fresh-database script clears that cache per sandbox.
5. The first mutation attempt in the browser surfaced a real product gap, not a test fault: the `(operator)` layout never mounted `StepUpDialog`, so `step_up_required` had no way to be completed inside the operator console. The layout now mounts it, and the spec completes the dialog once before resubmitting.
6. A regression of my own making: refactoring the setup-page token capture to a lazy `useState` initializer left the button permanently disabled because the initializer reads the fragment before hydration state settles in the prerendered page; the capture is back in a mount effect with a targeted lint exemption, matching how the fragment must be read exactly once.

## Not run / limits

- The full .NET solution test suite and full Chromium suite were not run; the required targeted backend filter and the three relevant browser specs were run instead.
- RESET-purpose tokens are defined in the schema and enforced by the same redemption path, but the operator-facing reset flow is S49 scope and is not yet surfaced anywhere.
