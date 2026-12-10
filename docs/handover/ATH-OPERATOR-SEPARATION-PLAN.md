# ATH-OPERATOR-SEPARATION-PLAN — Full separation of the operator console (S52–S54)

**Status: PROPOSED. Implementation not started.** Written 2026-12-10 on branch `devin/1796390759-ask-athera-assistant`, on top of `ccab6d8` (S46–S51 code complete, Owner acceptance pending).

- **Decided by the Owner in session (instruction, not a signature):** full separation (OD-40), one repository with separately built apps (OD-41), setup and reset links emailed to the customer only (OD-42). Google Workspace will not be in place before launch, so operators keep password + second factor.
- **Not yet decided:** the Owner has not approved this plan or the proposed defaults OD-43–OD-45 below. Do not start S52 before that approval.
- **Not yet recorded** in `docs/decisions/ATH-CR-019-operator-console.md`; S52 step 1 does that (unsigned).
- Nothing in this plan is deployed. OD-38 and OD-39 stay open.

## Why this plan exists

S51 separated the console and the customer app by address, routes, cookies and sessions. A review of the code on 2026-12-10 found that both sides are still coupled through credentials, sign-in storage and the database:

1. **The customer app's database login reaches operator sign-in records.** Policy `p_asp_net_users_app_all` (M57) is `FOR ALL TO athera_app USING (true)`. On the local dev database, `athera_app` with no actor context read all 6 rows of `identity.asp_net_users` including password hashes, one of them an operator's. It also holds `UPDATE` on `PasswordHash` and `INSERT` on sessions and passkeys, whose row policies key on `app.actor_user_id`, a value the credential holder sets.
2. **The console API holds `athera_app`** (`ConnectionStrings:Runtime`), because sign-in runs through the shared code. Tenant context (`app.tenant_id`) is chosen by whoever holds that login.
3. **`athera_operator` can create a workspace admin anywhere.** It may insert into `asp_net_users`, `user_accounts`, `tenant_memberships`, `entity_access_grants` and `account_setup_tokens`. "Only while the entity has no admin" and the audit rows are enforced in `OperatorConsoleMutationEndpoints`, not in the database. Its "active operator" policies trust `app.actor_user_id` set by the caller.
4. **Links are returned to operators.** Partner create, add admin, user reset link, operator create and operator setup-link all return `BuildSetupLink(...)` to the console. A reset keeps the user's second factor, so for a user without one, opening the link is a sign-in as that user. It is logged and visible to the customer, not prevented.
5. **Both sides share one Data Protection identity.** `AtheraDataProtection.ApplicationName` is `Orphac.Athera` for both, one key ring locally, the operations guide does not require separate rings, and the session-ticket protector purpose does not include the side. Read from code; not exploited in a test.
6. **One database.** A database, backup or migrator-credential leak exposes console and customer data together.

Not addressed by this plan: after it, `athera_app` can still read and overwrite *customer* password records without identifying a user. It no longer reaches operators. That needs its own slice.

## Resuming in a new session

- Read `AGENTS.md`, this document, `docs/design/slices/S51-design.md`, `docs/architecture/ATH-ADR-OPERATOR-001.md` and `docs/operations/ATH-OPS-OPERATOR-ACCESS-001.md`.
- Local stack: `scripts/dev/up.sh` (customer, 3200/5200) and `scripts/dev/up-operator.sh` (console, 3300/5400). A fresh environment has no operator account; `up-operator.sh` prints the `--create-operator` command.
- Known test baseline: `s44-assistant-intake` fails since before the operator console existed (`443dc7e`); `s02-dev-console` cannot share a run with the operator console and is run separately.
- Per-slice rules from `AGENTS.md` apply: design doc first, real PostgreSQL tests with the low-privilege logins, Ponytail and Impeccable reviews, evidence under `docs/evidence/Sxx/`, ledger row, local commit; no deploy without the Owner.

## Summary

Today the console and the customer app are one web build and one API binary run twice, on one database, with operators stored in the same sign-in tables as customers. This plan ends with three API builds and two web builds from one repository:

- **Customer app** (public): customer web + customer API + customer database. No console code, no console credential.
- **Management service** (private, lives beside the customer app): the only way staff tooling can change customer workspaces and accounts. A fixed list of named operations; no business records; never returns a link, password or token.
- **Console** (staff only, behind the S51 access gate): console web + console API + its own database holding operator accounts, sessions, roles, approvals, activity log, partner profiles and subscription terms. It holds no customer database login.

Owner rulings from this session (to be recorded unsigned in `ATH-CR-019` section 11):

| ID | Ruling |
|---|---|
| OD-40 | Full separation: console database, separate operator accounts, management service. |
| OD-41 | One repository, separately built apps with enforced reference rules. |
| OD-42 | First-admin, recovery-admin and password-reset links are emailed to the customer only. Operators never see them. |
| — | Google Workspace is not in place before launch, so operators keep password + second factor, stored in the console database. |

Defaults I am proposing (say so if you disagree):

| ID | Default |
|---|---|
| OD-43 | New-operator setup links are also emailed to the new operator, not shown to the super admin. The command line still prints the first operator's link once. Reason: a super admin who opens another operator's link controls that identity. |
| OD-44 | Existing local operator accounts and console history are not carried over; operators are recreated with the console command line. Nothing is deployed, so no production data is affected. Their second-factor secrets could not be moved anyway, because the console gets its own encryption key. |
| OD-45 | Customers keep seeing the operator's email as the actor on Orphac actions in their audit trail (today's behaviour, now stored as a label because the operator no longer exists in the customer database). |

OD-38 (passkey-only operators) and OD-39 (access service and hosting) stay open and do not block this work.

## Target architecture

```
Partner users ──► Customer web :3200 ──► Customer API :5200 ──(athera_app)──────────► Customer DB
                                                                                        ▲
                                         Management API :5500 ──(athera_management)─────┘
                                              ▲   private listener, service key + allowlist
Orphac staff ─► access gate ─► Console web :3300 ─► Console API :5400 ──(athera_ops_auth, athera_ops_console)──► Console DB
```

| Build | Project | May reference | Database login |
|---|---|---|---|
| Customer API | `src/Orphac.Athera.Api` | Modules, Identity | `athera_app` (+ `athera_migrator` for CLI) |
| Management API | `src/Orphac.Athera.Management.Api` (new) | Modules, Identity, Management.Contracts | `athera_management` |
| Console API | `src/Orphac.Athera.Operator.Api` (new) | Identity, Management.Contracts only | `athera_ops_auth`, `athera_ops_console` (+ `athera_ops_migrator` for CLI) |
| Shared sign-in library | `src/Orphac.Athera.Identity` (new) | — | — |
| Management contracts | `src/Orphac.Athera.Management.Contracts` (new) | — | — |
| Customer web | `apps/web` | `packages/web-shared` | — |
| Console web | `apps/operator` (new) | `packages/web-shared` | — |

### Who owns which data

| Data | Owner | Stored in |
|---|---|---|
| Operator accounts, passwords, second factors, sessions, setup links | Console | Console DB `identity.*` |
| Operator roster, roles, super-admin requests, activity log | Console | Console DB `operator.*` |
| Partner profile (legal name, contact, account owner, notes), subscription terms and history | Console | Console DB `operator.*` |
| Record of each change sent to the customer side | Console | Console DB `operator.operations` (new) |
| Workspaces, legal entities, effective status, enforced seat limit | Customer | Customer DB `platform.*` |
| Customer accounts, memberships, access, invitations, sessions, setup/reset links | Customer | Customer DB `identity.*` |
| Customer-visible audit of Orphac actions (OD-33) | Customer | Customer DB `audit.*` |
| Proof that a management change was applied | Customer | Customer DB `platform.management_receipts` (new) |
| Ledgers, stock, orders, invoices, documents | Customer | Customer DB; unreachable by the management login |

The customer app never calls the console. A console outage pauses administration only.

### Management service operations (the complete list)

Reads return metadata only. No operation returns a password record, second-factor secret, session ticket, token or link.

| Operation | Replaces | Role allowed | Notes |
|---|---|---|---|
| `QueryWorkspaces` | partner list | any operator | search, status, paging, optional include/exclude workspace-id list (max 10,000) so the console can apply its own subscription filter with exact totals |
| `GetWorkspace` | partner detail (customer half) | any | entities + has-admin flag, members + access summary, pending invitations, seat limit, pending-invitation seats |
| `QueryUsers`, `GetUser` | user list/detail | any | account, memberships, live-session metadata |
| `ProvisionWorkspace` | create partner | Sales, Super admin | workspace + first entity + baseline + first admin, then emails the setup link |
| `SetWorkspaceStatus` | suspend/resume | Sales, Super admin | expected-current-status check; archived refused |
| `SetSeatLimit` | subscription → seat limit | Sales, Super admin | takes plan name, status and seat limit as fields and writes the customer audit line itself; lowering removes nobody |
| `AddRecoveryAdmin` | add entity admin | Support, Super admin | refused unless the entity has no active admin grant; emails the setup link |
| `DeactivateUser`, `ReactivateUser`, `RevokeUserSessions` | S49 actions | Support, Super admin | deactivate also revokes sessions and open links |
| `SendAccountLink` | S49 reset link | Support, Super admin | emails a setup link (never signed in) or reset link; at most one per user per minute; second factor preserved |
| `GetReceipt` | — | any | lets the console learn whether an earlier change was applied |

Every change carries an operation id, a written reason and the acting operator (id, email, name, role). The service:
- accepts calls only from an allowed network address that present the service key (at least 32 characters, compared in constant time); anything else gets an empty 404; outside Development/Testing it refuses to start without both;
- re-checks the role-to-operation table itself (a second, independent check of the Sales/Support split that is application-only today);
- runs each change in one transaction that also writes the customer audit event, the account security event and a receipt keyed by operation id; a repeated operation id returns the stored result and changes nothing;
- refuses link-issuing operations up front when outgoing mail is not configured (`mail_unavailable`), so no account is created that nobody can reach.

Limits, stated plainly: a compromised console can still run these operations (suspend, deactivate, sign out, send reset mail to the customer's own address, create a new empty workspace). It cannot read business records, read or set credentials, or take over an existing account.

### Changes that span two databases

No distributed transaction. For each change the console API:
1. writes `operator.operations` as `PENDING` (operation id, type, actor, session, reason, request without secrets) and commits;
2. calls the management service with that operation id;
3. in one console transaction writes its own effects (profile, subscription term, activity-log event) and marks the operation `COMPLETED` or `FAILED`.

A background check in the console API picks up `PENDING` operations older than 30 seconds, asks `GetReceipt`, then completes step 3 or marks the operation failed. Partner detail shows when a change is still being confirmed.

### Email delivery

- Existing `IAccountSecurityMail` (SMTP, TLS, fails closed) moves to the shared library; the management service sends customer links, the console API sends operator links.
- New Development/Testing-only setting `Security:AccountMail:PickupDirectory`: mail is written as files to a private folder (`SmtpDeliveryMethod.SpecifiedPickupDirectory`). Startup refuses this setting in any other environment.
- If sending fails after the account is saved, the link is revoked and the console shows "created, email not sent" with a Resend action.
- Console screens that showed a link once now show "Setup email sent to …" and Resend.

## Implementation steps

Three slices, each ending with its own gate, evidence folder, ledger row and local commit. Every step builds and passes its listed tests before the next starts.

### S52 — Management service and emailed links (database still shared)

1. **Docs first.** `docs/design/slices/S52-design.md`; `ATH-CR-019` section 11 (OD-40…OD-45, unsigned); `ATH-ADR-OPERATOR-001` gains a "Full separation (S52–S54)" section and marks the superseded statements.
2. **Contracts project.** `src/Orphac.Athera.Management.Contracts`: request/response records for the operations above, `OperatorActor` record, operation-name constants, role table.
3. **Customer migration M63.**
   - `platform.management_receipts` (operation id primary key, operation, result json, created at).
   - `audit.audit_events.actor_label` (nullable text).
   - `platform.current_management_operation_id()` reading transaction-local `app.management_operation_id`.
   - Grants and policies for new login `athera_management` on exactly the tables the console writes today in `platform`, `identity`, `audit` and the entity-baseline tables, each policy requiring a non-empty operation id (missing context denies). No grant in any business schema or the `operator` schema.
   - `operator.operations` table with policies like the other operator tables.
   - `athera_operator` grants are left as they are in this slice; the role is removed from the customer database in S53.
   - `Down` restores the M62 structure; down/up/up test.
4. **Role provisioning.** `scripts/dev/bootstrap-postgres.sh`, `e2e-fresh-db.sh`, `PostgresTestDatabaseFixture`, CI: create `athera_management` (no superuser, no bypass, fixed `search_path`) before migrating.
5. **Management API host.** `src/Orphac.Athera.Management.Api` with a namespaced `Program` class (not top-level statements, so three hosts can be loaded in one test project). Network allowlist + service-key middleware first in the pipeline. Handlers are the customer-side halves of today's `OperatorConsole*Endpoints`, moved here: provisioning (`Tenant`, `LegalEntity`, `EntityBaseline`, `InsertPasswordlessUserAsync`, `IssueSetupTokenAsync`), lifecycle, seat limit, recovery admin, user actions, the read queries. No Identity cookie auth, no Data Protection.
6. **Mail.** Pickup-directory mode; setup/reset mail templates (Indonesian then English, link, expiry, "ignore if unexpected"); send-after-commit with revoke on failure.
7. **Console endpoints rewired** (still inside `Orphac.Athera.Api` on the operator plane for now): each endpoint becomes console-side validation → `operator.operations` → `ManagementClient` (typed `HttpClient`, same key-header pattern as `AssistantServiceClient`) → console-side writes through `OperatorDb`. Remove every link from operator responses (`CreateOperatorPartnerResponse`, `AddOperatorEntityAdminResponse`, `OperatorUserSetupLinkResponse`, `CreateOperatorResponse`, `OperatorSetupLinkResponse`); drop `isOperator` from user list/detail. Add the pending-operation background check.
8. **Customer audit list.** `AdminAndApprovalEndpoints` audit query becomes a left join showing `actor_label` when the actor is not a customer account.
9. **Web.** Operator pages show "email sent" + Resend instead of a link; regenerate the API types; update `operatorMessages.ts`; Vitest for S47/S49/S50 screens.
10. **Tests.**
    - New `Infrastructure/OperatorTestKit.cs`: one shared `SeedOperatorAsync`, `SignInOperatorWithMfaAsync`, three-host builder (customer, management, console with the console's `HttpClient` wired to the management test server), capturing mail double. The S46–S50 files stop carrying their own copies.
    - New `S52ManagementServicePostgresTests`: bad key / wrong network → empty 404; role table refused per operation; `athera_management` exact grant sweep and denial on a ledger, stock and invoice table and on `PasswordHash`; missing operation id denies; repeated operation id applies once; recovery admin refused when an admin grant exists; link operations refused without mail; no response body contains a token; mail failure revokes the link; console crash between steps 2 and 3 is completed by the background check; customer audit shows the operator label.
    - S46–S50 suites ported onto the kit; link assertions read the captured mail.
11. **Scripts and browser tests.** `up-operator.sh` also starts the management API on 5500 with a generated service key and a pickup directory; `playwright.config.ts` adds the management server; `e2e/operator-account.ts` and S47/S49/S50 specs read links from the pickup directory; new `scripts/dev/last-mail.sh <email>` prints the newest local mail for manual testing.
12. **Gate S52.** Ponytail review, Impeccable review of the changed console screens and mail copy, full `dotnet test`, web checks, full fresh-database Chromium, `docs/evidence/S52/`, ledger, commit.

### S53 — Console database, operator accounts, console API build

1. **Design doc** `S53-design.md`.
2. **Shared sign-in library (pure move, no behaviour change).** New `src/Orphac.Athera.Identity`:
   - from `Modules/Identity` and `Modules/Audit`: `ApplicationUser`, `ApplicationRole`, `UserAccount`, `UserSession`, `LoginChallenge`, account security events, `IdentityTokenProtection`, `ProtectedUserStore`, `AtheraPasswordHasher`, `SessionAccess`, `SupportedLocales`, the token-hash helper;
   - from `Api/Security`: `PostgresTicketStore`, `SessionRotation`, `ActorScope`, `StepUpRequirement`, `AtheraSession`, `VerifiedAuthGrantContext`, `AtheraSignInManager`, `LoginAttemptLimiter`, `CsrfProtectionMiddleware`, `OriginValidator`, `AtheraDataProtection`, `PasskeyRelyingParty`, `AccountSecurityMail`;
   - from `Api/Endpoints`: `HealthAndAuthEndpoints`, `SecurityAuthEndpoints`, `AccountCredentialEndpoints`, `AccountSetupEndpoints`, `ProblemResults`, auth contracts;
   - new abstract `IdentityDbContextBase : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>` carrying the identity sets and their model configuration; `AtheraDbContext` derives from it; the moved code depends on the base type;
   - new `IAuthHostHooks` (may this account sign in here; may this setup link be redeemed here; extra fields for `/api/auth/me`; session cookie names; session side value) plus `AddAtheraAuth()` / `MapAtheraAuthEndpoints()`; `Program.cs` auth wiring moves behind them.
   - Types keep their current namespaces in this step so the diff is a move. Gate: full `dotnet test` unchanged in count and result.
3. **Console database.** `OpsDbContext : IdentityDbContextBase` and its own migration stream inside `Orphac.Athera.Operator.Api`:
   - `O01_Initial`: identity tables (users, tokens, passkeys, `user_accounts`, `user_sessions`, `login_challenges`, `login_throttles`, `account_setup_tokens`), `audit.account_security_events`, `platform.current_actor_user_id()` / `current_setup_token_hash()`, and the `operator` schema as it stands after M63 (`operators`, `super_admin_requests`, `audit_events`, `workspace_profiles`, `subscription_terms`, `operations`) with the append-only triggers, roster policies and the super-admin approval trigger. Foreign keys to workspaces become plain ids.
   - Logins: `athera_ops_migrator` (owner, CLI), `athera_ops_auth` (sign-in and sessions, owner-scoped rows as `athera_app` has today), `athera_ops_console` (console data, policies require an active operator; approval trigger keyed on this login). `CONNECT` on the console database is revoked from PUBLIC and granted only to these three; they get no `CONNECT` on the customer database.
4. **Console API host.** `src/Orphac.Athera.Operator.Api`, namespaced `Program`: `OperatorAccessGate`, `JwksCache`, `OperatorGate`, `OperatorRoles`, `OperatorDb`, the four operator endpoint groups, `ManagementClient`, pending-operation check, CLI modes `--migrate`, `--create-operator`, `--disable-operator`, `--export-openapi`. Own Data Protection application name, key ring and certificate. Hooks: sign-in requires an active operator and, when configured, the access-pass email match.
5. **Customer API becomes customer-only.** Remove `AtheraPlane`, `PlaneSignInRules`, operator endpoint mapping, operator CLI modes, `OperatorConsole:*` settings and the `Athera:Plane` switch from `Orphac.Athera.Api`.
6. **Customer migration M64.** Drop the `operator` schema, the operator-membership trigger, every `athera_operator` grant and policy, and the operator rows in `identity` (see OD-44); `account_setup_tokens.issued_by_operator_user_id` loses its foreign key. `Down` restores structure without data; down/up/up test. Remove `athera_operator` from bootstrap, fixture, scripts and CI.
7. **Contracts.** `docs/contracts/openapi.v1.json` (customer, operator paths gone) and new `docs/contracts/openapi.operator.v1.json`.
8. **Tests.**
   - `OperatorTestKit` switches to the console database and the new host types; S46–S50 suites follow through the kit.
   - New `S53ConsoleDatabasePostgresTests`: customer logins cannot connect to the console database and console logins cannot connect to the customer database; a customer session cookie and a customer-ring-sealed ticket are rejected by the console and the reverse; the same email can exist on both sides as unrelated accounts; console logins' exact grant sweeps; roster and promotion refusals from S50 still hold on the new logins; O01 and M64 down/up/up; the console API starts and serves with no customer connection string present.
   - S51 suite: cross-side replay cases move here; plane-switch cases are deleted with the switch.
   - Unit test `SolutionReferenceRulesTests`: reads the `.csproj` files and fails if the console API references Modules, the customer API references the console or management projects, or the management API references the console.
9. **Scripts.** `bootstrap-postgres.sh` creates database `athera_ops` and the three logins; `up.sh` is customer-only; `up-operator.sh` starts management API, console API and console web and prints the new create-operator command; `e2e-fresh-db.sh --operator-console` allocates a fresh console database too; separate local key ring folder for the console.
10. **Gate S53** as in S52, evidence in `docs/evidence/S53/`.

### S54 — Console web app, repository rules, deployment guide

1. **Design doc** `S54-design.md`. Read the Next.js 16 guides under `node_modules/next/dist/docs/` (transpilePackages, turbopack root, output tracing, CSP) before writing any Next.js code.
2. **npm workspaces.** Root `package.json` with workspaces `apps/*` and `packages/*`; one root lockfile generated with `npm install --before=<7 days ago>` and compared against the old lockfile so no fresh release slips in.
3. **`packages/web-shared`.** Login form, setup-account form, account security panels, `StepUpDialog`, locale and theme providers and toggles, the `/api` proxy route handler, the security-header builder used by `proxy.ts`, the CSRF-aware fetch core, design tokens from `globals.css`, and the `login` / `profile` / `stepUp` / shared `shell` message groups split out of `messages.ts`.
4. **`apps/operator`.** The `(operator)` routes, `components/operator`, `operatorMessages.ts`, its own `proxy.ts` (console paths only, `no-store`, `noindex`), generated types from the operator contract, the S46–S50 Vitest files. Paths stay `/operator/...` to keep links and specs stable.
5. **`apps/web`.** Remove operator routes, components, messages, `lib/plane.ts` and the plane branch in `proxy.ts`; types regenerate from the customer contract.
6. **Browser tests.** Stay in `apps/web/e2e` because flows cross both apps; the config starts customer, management and console servers from their own builds; new `s54-separate-builds.spec.ts`.
7. **Repository rules.** `.github/CODEOWNERS` for `apps/operator/`, `src/Orphac.Athera.Operator.Api/`, `src/Orphac.Athera.Management.*`; CI runs lint, typecheck, tests, build and `api:check` per web app and a build-output check that the customer bundle contains no operator route and the console bundle no customer route.
8. **Deployment guide** (`docs/operations/ATH-OPS-OPERATOR-ACCESS-001.md`): separate database server for the console; each login accepted only from its own server's address; separate key rings, secrets and backup access; management listener on a private interface; console server has no network route to the customer database; outgoing mail settings; checklist. Owner actions, not executed here.
9. **Docs.** `PRODUCT.md`, `DESIGN.md` if console screens changed, ADR final state, `AGENTS.md` build/run commands, S46–S51 UAT access notes.
10. **Final gate.** Ponytail and Impeccable reviews; full `dotnet test`; both web apps' checks; full fresh-database Chromium (known baseline: `s44-assistant-intake` fails since before the console existed; `s02-dev-console` runs separately); `docs/evidence/S54/`; ledger; commit.

## Files to modify

New
- `src/Orphac.Athera.Identity/`, `src/Orphac.Athera.Management.Contracts/`, `src/Orphac.Athera.Management.Api/`, `src/Orphac.Athera.Operator.Api/` (incl. `Persistence/OpsDbContext.cs`, `Persistence/Migrations/O01_Initial.cs`)
- `src/Orphac.Athera.Modules/Persistence/Migrations/…M63_ManagementService.cs`, `…M64_RemoveOperatorSchema.cs`
- `apps/operator/`, `packages/web-shared/`, root `package.json` + lockfile
- `tests/…/Infrastructure/OperatorTestKit.cs`, `S52ManagementServicePostgresTests.cs`, `S53ConsoleDatabasePostgresTests.cs`, `tests/Orphac.Athera.UnitTests/SolutionReferenceRulesTests.cs`
- `apps/web/e2e/s54-separate-builds.spec.ts`, `scripts/dev/last-mail.sh`, `.github/CODEOWNERS`
- `docs/design/slices/S52-design.md`, `S53-design.md`, `S54-design.md`, `docs/evidence/S52…S54/`, `docs/contracts/openapi.operator.v1.json`

Changed
- `src/Orphac.Athera.Api/Program.cs` — auth wiring behind `AddAtheraAuth`; plane switch and operator modes removed
- `src/Orphac.Athera.Api/Endpoints/Operator*.cs`, `Security/Operator*.cs`, `JwksCache.cs` — split between Management API and Console API, then deleted here
- `src/Orphac.Athera.Api/Endpoints/AdminAndApprovalEndpoints.cs` — audit actor label
- `src/Orphac.Athera.Modules/Persistence/AtheraDbContext.cs` — derives from the shared base
- `Orphac.Athera.sln`, `Directory.Packages.props` (no new packages expected)
- `tests/…/Infrastructure/PostgresTestDatabaseFixture.cs`, `PlaneHosts.cs`, `S46…S51*PostgresTests.cs`, `OperatorAccessGateTests.cs`, `OperatorRolesTests.cs`
- `apps/web/src/proxy.ts`, `next.config.ts`, `src/lib/api/*`, `src/lib/i18n/messages.ts`, `playwright.config.ts`, `e2e/operator-account.ts`, `e2e/s46…s51*.spec.ts`
- `scripts/dev/bootstrap-postgres.sh`, `up.sh`, `up-operator.sh`, `e2e-fresh-db.sh`, `.github/workflows/ci.yml`
- `docs/decisions/ATH-CR-019-operator-console.md`, `docs/architecture/ATH-ADR-OPERATOR-001.md`, `docs/operations/ATH-OPS-OPERATOR-ACCESS-001.md`, `docs/contracts/openapi.v1.json`, `docs/implementation/WORKSTREAM-STATE.md`, `PRODUCT.md`, `AGENTS.md`

## Verification

- [ ] Per step: `dotnet build` with zero warnings and the targeted integration classes named in the step, on real PostgreSQL with the low-privilege logins.
- [ ] Per slice gate: `dotnet test Orphac.Athera.sln`; for each web app `npm run typecheck`, `lint`, `test`, `build`, `api:check`; `scripts/dev/e2e-fresh-db.sh --operator-console` full Chromium run; results and logs in `docs/evidence/Sxx/` with counts.
- [ ] Boundary proofs that must exist as tests by the end:
  - customer login cannot connect to the console database, console logins cannot connect to the customer database;
  - the console API runs with no customer connection string and its project references no customer persistence code;
  - `athera_management` cannot read a ledger, stock or invoice row or any password record;
  - no management or console response contains a link or token;
  - a session or sealed ticket from one side is rejected on the other;
  - a retried operation is applied once; a console crash mid-change is completed or marked failed;
  - the customer app keeps working with the console and management service stopped;
  - disabled operator or wrong role is refused by both the console and the management service.
- [ ] Manual check for you after S54: `scripts/dev/up.sh` and `scripts/dev/up-operator.sh`, create an operator with the printed command, read its setup mail with `scripts/dev/last-mail.sh`, create a partner and confirm the console shows no link.

## Risks and considerations

- **Size.** This touches all sign-in code and every operator test. The sign-in move is done as a no-behaviour-change step with the full suite as the safety net before anything else changes.
- **Not atomic across databases.** Creating a partner is no longer one all-or-nothing transaction. The operation record, the customer-side receipt and the background check cover the gap; the crash windows are tested.
- **Email becomes required.** Partner creation and resets fail closed without outgoing mail. Production SMTP is an Owner action; local work uses the pickup folder.
- **Local is weaker than production.** Locally both databases sit in one PostgreSQL server with distinct logins; only a separate server (deployment guide) protects against a server or backup leak.
- **Local operator accounts are dropped** by M64 and must be recreated (OD-44). Your `admin@orphac.local` account is affected.
- **Lockfile regeneration** when moving to npm workspaces; pinned to releases at least 7 days old and diffed.
- **Not fixed by this plan:** the customer app's own database login can still read and overwrite customer password records without identifying a user. It no longer reaches operators, but it deserves its own slice.
- **Longer test runs** with three API hosts; hosts and seeded databases are shared per test class.
- **Still unsigned:** `ATH-CR-019`; S46–S51 acceptance stays pending. Nothing is pushed or deployed by this plan.
