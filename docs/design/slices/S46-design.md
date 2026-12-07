# S46 Design - Operator plane and read-only directory

**Status:** engineering design only; Product Owner acceptance pending.

## Purpose and ownership
S46 creates the internal Orphac operator plane and a read-only directory. One partner is one tenant/workspace. The new Operator module owns `operator.operators` and `operator.audit_events`; it owns no business record. S46 has no tenant-data mutation endpoint.

## Security flow
1. An operator signs in through the normal ASP.NET Core Identity flow and completes MFA.
2. Every `/api/operator/*` route requires authentication and passes `OperatorGate`: validated server session, active account, active row in `operator.operators`, and `mfa` in the session row's server-side `amr` array.
3. `OperatorDb` uses `ConnectionStrings:Operator`, begins one transaction and sets transaction-local `app.actor_user_id` before every query.
4. PostgreSQL RLS repeats the active-operator check. No business schema privilege exists.
5. Every response is no-store. Read SQL projects only granted columns; Identity `UserManager` and the full `ApplicationUser` entity are never used on the operator connection.

Session `amr` distinguishes recovery-code completion (`recovery`, not accepted) from live second-factor proof (`mfa`, accepted), but does not distinguish TOTP from passkey inside `mfa`. The gate therefore accepts the existing `mfa` marker only; this limitation is recorded in ATH-ADR-OPERATOR-001. CLI operator creation uses an environment-supplied initial password in S46. S47 replaces that onboarding path with one-time setup links.

## Schema
M57 creates schema `operator` with:

- `operators(user_id uuid PK -> identity.asp_net_users, display_name, status ACTIVE|DISABLED, created_at_utc, created_by, disabled_at_utc, version)`;
- append-only `audit_events(event_id, operator_user_id nullable for CLI, session_id nullable, event_type, tenant_id nullable, subject_type, subject_id, reason nullable, payload_json jsonb, ip inet nullable, user_agent nullable, occurred_at_utc)`.

Both tables use forced RLS. UPDATE and DELETE on audit events are denied by trigger. `operator.is_operator(uuid)` is the one reviewed definer function used only by the tenant-membership guard trigger.

`athera_app` can select only its own operator row. `athera_operator` receives the S46 fixed read allow-list on platform/identity metadata plus SELECT/INSERT on audit events. All directory policies use `operator.current_operator_is_active()`; the operator self-row policy cannot do so without RLS recursion and directly requires the current actor plus ACTIVE status instead. Previously unprotected `identity.asp_net_users` and `identity.user_accounts` gain forced RLS with byte-for-byte permissive runtime/migrator policies plus the operator policy.

## API
Mapped only when enabled or during offline OpenAPI export:

- `GET /api/operator/partners?search&status&page&pageSize` - tenant id/code/name/status, entity count, active seats, latest member sign-in, created time and total count.
- `GET /api/operator/partners/{tenantId}` - partner summary, entities, members with MFA/sign-in/grant summary and pending invitations without token material.
- `GET /api/operator/users?search&page&pageSize` - account directory with MFA, sign-in, workspace count and operator flag.
- `GET /api/operator/users/{userId}` - account detail, memberships and live session metadata without tickets/passkey state.
- `GET /api/operator/activity?page&pageSize` - newest operator audit rows with operator email.

Errors: `operator_forbidden` for non/inactive operators, `operator_mfa_required` for sessions without MFA evidence, `partner_not_found` and `user_not_found`.

## CLI
Migrator-only commands:

- `--create-operator <email> --name <display name>` with `ATHERA_OPERATOR_PASSWORD` from the environment only; validated by Identity, distinct from the demo password. It creates the Identity user, profile and roster row atomically. Operators are always new, dedicated accounts: it refuses any email that already has an account, refuses existing operators, and writes `OPERATOR_CREATED` with `operator_user_id NULL`; the roster row records `created_by='cli'`.
- `--disable-operator <email>` marks DISABLED, writes `OPERATOR_DISABLED` with `operator_user_id NULL`, and revokes live sessions.

## Web
A separate `(operator)` route group and `OperatorShell` provide Partners, Users and Activity navigation, a clear internal marker, account menu/sign-out and a profile link for MFA. There is no workspace navigation and no Ask Athera. Non-operators see the same denial style as dev-admin; operators without MFA are directed to `/profile`. An operator with zero workspaces lands on `/operator`; profile/MFA remains usable with no workspace.

## Tests and evidence
Real PostgreSQL integration tests prove route gating, startup fail-closed configuration, anonymous/non-operator/MFA/disabled denial, seeded directory correctness, secret-column absence, exact grant sweep, no-actor/non-operator zero-row behavior, business-table denial, membership trigger, append-only audit, CLI create/disable, migration down/up/up and unchanged runtime behavior. Web Vitest and Playwright cover pages and capture desktop/mobile screenshots without secrets in `docs/evidence/S46/`.
