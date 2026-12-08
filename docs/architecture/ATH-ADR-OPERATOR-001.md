# ATH-ADR-OPERATOR-001 - Operator control plane

**Status:** Accepted for engineering on the Owner's 2026-12-07 session instruction; `ATH-CR-019` is unsigned.
**Date:** 2026-12-07

## Decision
Athera has a separate operator plane for internal Orphac staff. It uses:

- a PostgreSQL login role `athera_operator` (`NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS`, fixed `search_path`) and `ConnectionStrings:Operator`;
- `/api/operator/*` routes that exist only when `OperatorConsole:Enabled=true` (or during offline OpenAPI export);
- `operator.operators` as the server-side roster of active operators and `operator.audit_events` as the append-only operator evidence log;
- `OperatorDb`, which opens a context on the operator connection and runs each request in one transaction with transaction-local `app.actor_user_id`;
- `OperatorGate`, which requires a validated server-side session, an active account, an active operator row and MFA evidence in the session row.

ASP.NET Core Identity remains the only credential authority. Operators are ordinary Identity users plus an operator roster row, but they cannot hold tenant memberships. A trigger on `identity.tenant_memberships` rejects operator membership in every plane.

## Final write allow-list (S46-S49, enforced by the exact-match sweep test)
Beyond the S46 read directory, `athera_operator` holds exactly these write privileges, each behind a policy that requires an active operator actor:

- INSERT: `platform.tenants`, `platform.legal_entities`, `identity.user_accounts`, `identity.tenant_memberships`, `identity.entity_access_grants`, `audit.audit_events`, `audit.account_security_events`, `operator.audit_events`, `operator.subscription_terms` (append-only), `identity.account_setup_tokens` and the entity-baseline tables (approval policies, delivery tolerance, invoice match policies, warehouses, locations).
- INSERT column-only on `identity.asp_net_users` (never `PasswordHash`).
- UPDATE column-only on `platform.tenants` (`status`, `name`, `updated_at_utc`, `version`, `seat_limit`), on `identity.user_accounts` (`is_active`, `updated_at_utc`, `version`), on `identity.user_sessions` (`revoked_at`) and on `identity.account_setup_tokens` (`revoked_at_utc`).
- `operator.workspace_profiles` full access.

No UPDATE or DELETE grant exists anywhere else, so every mutation surface is one of the reviewed operator actions. Operator account actions (S49) never target operator accounts; operators are managed only by the deployment CLI. The operator add-admin path stays exempt from seat enforcement because it is the recovery path under OD-31.

## Database boundary
`athera_operator` has no privilege on any business schema. Its S46 privileges are the fixed read directory allow-list implemented by M57; later slices add exactly the write privileges they need. Every directory policy for the operator role also calls `operator.current_operator_is_active()`, so possession of the role credential alone reads nothing unless the transaction names an active operator actor. The one exception is the self-row policy on `operator.operators`: calling that function there would recurse through the same policy, so it directly requires `user_id = platform.current_actor_user_id()` and `status = ACTIVE`, the same gate in stricter form.

`athera_app` gains no cross-tenant power. It may select only its own `operator.operators` row so `/api/auth/me` can report `isOperator`; it has no other privilege in the operator schema.

## Reviewed SECURITY DEFINER helper
`operator.is_operator(uuid)` is the single reviewed `SECURITY DEFINER` helper added for the operator plane. It is owned by `athera_migrator`, uses `SET search_path = pg_catalog`, fully qualifies its table reference, has `EXECUTE` revoked from PUBLIC, and grants execute only to `athera_app` and `athera_operator`. Its sole use is the membership trigger. RLS on `operator.operators` would otherwise make the trigger depend on the writing role's visibility and either fail closed for legitimate migrations or require broader reads. The function returns only a boolean and exposes no row content.

## MFA evidence
Session rows store the authentication-method reference value `mfa` after a second-factor sign-in or elevation. Recovery-code completion is recorded separately as `recovery` and does not earn `mfa`, so it cannot pass the operator gate. The current store does not distinguish TOTP from passkey inside `mfa`; S46 accepts either because both are live enrolled second-factor proofs. A future schema change may record the concrete factor if a narrower policy is needed.

## Deployment
Recommended production arrangement is a separate internal instance of the same binary with only the operator console enabled and network access restricted to Orphac staff. Running the console in the same process as the public API is supported for development, but a compromise of that process exposes both runtime and operator database credentials. This risk is accepted only for local engineering evidence, not hidden. The `athera_operator` login role must exist before M57 runs: role-dependent grants and policies are deliberately guarded with `IF EXISTS` for partially provisioned environments and are not retrofitted by later migrations.

## Consequences
- This is the only sanctioned cross-tenant path, and it is limited to tenant, account, membership, session and subscription metadata.
- Business records stay unreachable by construction through database grants.
- Operator audit rows are append-only and carry actor, session, reason, payload, IP, user agent and UTC time.
