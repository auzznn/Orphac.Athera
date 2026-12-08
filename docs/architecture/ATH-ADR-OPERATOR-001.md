# ATH-ADR-OPERATOR-001 - Operator control plane

**Status:** Accepted for engineering on the Owner's 2026-12-07 session instruction; `ATH-CR-019` is unsigned.
**Date:** 2026-12-07

## Decision
Athera has a separate operator plane for internal Orphac staff. It uses:

- a PostgreSQL login role `athera_operator` (`NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS`, fixed `search_path`) and `ConnectionStrings:Operator`;
- `/api/operator/*` routes that exist only when the deployment runs as the operator plane (`Athera:Plane=Operator`), plus during offline OpenAPI export;
- `operator.operators` as the server-side roster of active operators and `operator.audit_events` as the append-only operator evidence log;
- `OperatorDb`, which opens a context on the operator connection and runs each request in one transaction with transaction-local `app.actor_user_id`;
- `OperatorGate`, which requires a validated server-side session, an active account, an active operator row and MFA evidence in the session row.

ASP.NET Core Identity remains the only credential authority. Operators are ordinary Identity users plus an operator roster row, but they cannot hold tenant memberships. A trigger on `identity.tenant_memberships` rejects operator membership in every plane.

## Plane separation (S51)

Since S51 the console is a physically separate deployment of the same binary and the same web build, not a feature flag. `Athera:Plane` (`Customer` default | `Operator`) is read once at startup and decides everything:

- The customer plane never maps `/api/operator/*` and refuses to start while `ConnectionStrings:Operator` is set; the operator plane maps only health, the auth family and the operator routes, and refuses to start without the operator connection. Outside Development/Testing the operator plane additionally refuses to start without a complete `OperatorConsole:Access:ProxyAssertion` block and a non-empty `AllowedNetworks` list.
- Sessions are plane-bound: `identity.user_sessions.plane` (M62) is written at issuance, copied on rotation, and a mismatch validates as unauthenticated. Cookie names differ per plane (`athera.ops.session`, `athera.ops.csrf`, `athera.ops.mfa-pending`), so a session cookie from one plane is not even read on the other.
- Sign-in is plane-bound: operators (any roster row) cannot authenticate on the customer plane, and only ACTIVE operators authenticate on the operator plane; every wrong-plane failure is the uniform `invalid_credentials`, indistinguishable from a wrong password. Wrong-plane setup tokens are `setup_link_invalid` without being consumed.
- The operator access gate is the first middleware on the operator plane: a CIDR allowlist over the raw connection peer (`X-Forwarded-For` is never trusted) plus, when configured, the proxy's signed-JWT assertion (generic: Cloudflare Access, Google IAP). Failures are a bare 404 with no body. The asserted email is bound both at sign-in and in `RequireOperator`. See `docs/operations/ATH-OPS-OPERATOR-ACCESS-001.md`.
- The web deployment reads `ATHERA_PLANE` at runtime: one build serves both planes. The customer plane answers `/operator/*` with 404; the operator plane serves only the console surface, the auth pages and framework assets, redirects `/` to `/operator`, and adds `Cache-Control: no-store` and `X-Robots-Tag: noindex` on top of the CSP nonce headers both planes send.

The write allow-list below is unchanged by the plane split: the separation decides who can reach the surface at all; the role grants and policies decide what the surface may do.

## Final write allow-list (S46-S50, enforced by the exact-match sweep test)
Beyond the S46 read directory, `athera_operator` holds exactly these write privileges, each behind a policy that requires an active operator actor:

- INSERT: `platform.tenants`, `platform.legal_entities`, `identity.user_accounts`, `identity.tenant_memberships`, `identity.entity_access_grants`, `audit.audit_events`, `audit.account_security_events`, `operator.audit_events`, `operator.subscription_terms` (append-only), `identity.account_setup_tokens` and the entity-baseline tables (approval policies, delivery tolerance, invoice match policies, warehouses, locations).
- INSERT column-only on `identity.asp_net_users` (never `PasswordHash`).
- UPDATE column-only on `platform.tenants` (`status`, `name`, `updated_at_utc`, `version`, `seat_limit`), on `identity.user_accounts` (`is_active`, `updated_at_utc`, `version`), on `identity.user_sessions` (`revoked_at`), on `identity.account_setup_tokens` (`revoked_at_utc`), on `operator.operators` (`role`, `status`, `disabled_at_utc`, `version`) and on `operator.super_admin_requests` (`status`, `decided_by_user_id`, `decided_at_utc`, `decision_reason`, `version`).
- INSERT on `operator.operators` (never with role SUPER_ADMIN, enforced by policy) and SELECT/INSERT on `operator.super_admin_requests`.
- `operator.workspace_profiles` full access.

No UPDATE or DELETE grant exists anywhere else, so every mutation surface is one of the reviewed operator actions. Operator account actions (S49) never target operator accounts. Since S50, operators are managed in the console by super admins under the roster rules; the deployment CLI remains the bootstrap path for the first operator, for adding a second super admin when only one exists (the in-console approval flow needs a second approver), and as break-glass recovery. The operator add-admin path stays exempt from seat enforcement because it is the recovery path under OD-31.

## Operator roles (S50)
S50 adds `role` (SALES, SUPPORT, SUPER_ADMIN) and the team-management surface. Enforcement is split deliberately: the escalation-critical surface — roster writes and super-admin promotion — is enforced at the database level through the roster policies, the `WITH CHECK` clause that refuses a direct SUPER_ADMIN insert, and the `enforce_super_admin_approval` trigger scoped to `session_user = 'athera_operator'` (inside SECURITY DEFINER, `current_user` is the owner, so the trigger keys on `session_user`), which requires an approved same-transaction request decided by the acting super admin. The Sales/Support split over partner and customer-user mutations is application-level through the `RequireOperatorRole` endpoint filter. This boundary is enforcement by application code only: a defect in `RequireOperatorRole` would let a Sales or Support operator perform the other role's partner or customer-user actions, and the database would not stop it, because the S47–S49 policies check only for an active operator. The database enforces the escalation-critical invariants (roster writes, super-admin promotion, request integrity); the role split over tenant-facing actions is accepted as application-level enforcement and the filter is covered by per-endpoint integration tests. `operator.current_operator_role()` is the second reviewed SECURITY DEFINER helper, hardened exactly like `operator.is_operator` (owned by athera_migrator, `SET search_path = pg_catalog`, fully qualified reference, EXECUTE revoked from PUBLIC, granted only where needed). Request-row integrity is enforced at the database level: the insert policy requires the requester to be the acting operator with an undecided PENDING row (a super admin cannot forge another operator as requester nor insert a pre-approved row); the update policy restricts decisions to undecided PENDING rows and requires `decided_by` to be the acting operator, with the narrow exception of an actorless EXPIRED transition used by the create-request sweep; the trigger additionally requires the approval not to be expired at decision time (`expires_at_utc > decided_at_utc`).

## Database boundary
`athera_operator` has no privilege on any business schema. Its S46 privileges are the fixed read directory allow-list implemented by M57; later slices add exactly the write privileges they need. Every directory policy for the operator role also calls `operator.current_operator_is_active()`, so possession of the role credential alone reads nothing unless the transaction names an active operator actor. The one exception is the self-row policy on `operator.operators`: calling that function there would recurse through the same policy, so it directly requires `user_id = platform.current_actor_user_id()` and `status = ACTIVE`, the same gate in stricter form.

`athera_app` gains no cross-tenant power. It may select only its own `operator.operators` row so `/api/auth/me` can report `isOperator`; it has no other privilege in the operator schema.

## Reviewed SECURITY DEFINER helper
`operator.is_operator(uuid)` is the first reviewed `SECURITY DEFINER` helper added for the operator plane. It is owned by `athera_migrator`, uses `SET search_path = pg_catalog`, fully qualifies its table reference, has `EXECUTE` revoked from PUBLIC, and grants execute only to `athera_app` and `athera_operator`. Its sole use is the membership trigger. RLS on `operator.operators` would otherwise make the trigger depend on the writing role's visibility and either fail closed for legitimate migrations or require broader reads. The function returns only a boolean and exposes no row content.

## MFA evidence
Session rows store the authentication-method reference value `mfa` after a second-factor sign-in or elevation. Recovery-code completion is recorded separately as `recovery` and does not earn `mfa`, so it cannot pass the operator gate. The current store does not distinguish TOTP from passkey inside `mfa`; S46 accepts either because both are live enrolled second-factor proofs. A future schema change may record the concrete factor if a narrower policy is needed.

## Deployment
Recommended production arrangement is a separate internal instance of the same binary with only the operator console enabled and network access restricted to Orphac staff. Running the console in the same process as the public API is supported for development, but a compromise of that process exposes both runtime and operator database credentials. This risk is accepted only for local engineering evidence, not hidden. The `athera_operator` login role must exist before M57 runs: role-dependent grants and policies are deliberately guarded with `IF EXISTS` for partially provisioned environments and are not retrofitted by later migrations.

## Consequences
- This is the only sanctioned cross-tenant path, and it is limited to tenant, account, membership, session and subscription metadata.
- Business records stay unreachable by construction through database grants.
- Operator audit rows are append-only and carry actor, session, reason, payload, IP, user agent and UTC time.
