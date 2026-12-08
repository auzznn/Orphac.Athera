# S50 — Operator roles and team management

**Status: CODE_COMPLETE; ENGINEERING_PASS; Owner acceptance PENDING.** Owner approved OD-36/OD-37 defaults on 2026-12-08. Roadmap: `docs/product/ATH-OPERATOR-SLICES-004.md`; ADR: `docs/architecture/ATH-ADR-OPERATOR-001.md`; rulings: `ATH-CR-019` §9 (Owner instruction of 2026-12-08, unsigned). Depends on S46–S49.

## Why
Today every operator can do everything, and operators are created only from the command line. The Owner ruled on 2026-12-08:

1. Operators get roles: **Sales**, **Support**, **Super admin**.
2. A super admin may add operators from the console.
3. Only promotion to super admin needs a second super admin's approval. Adding a Sales or Support operator does not.

The CLI stays as the emergency path.

## Module ownership
Operator module. No customer-plane table changes except `/api/auth/me` reporting the operator role. No business schema is touched.

## Role matrix (enforced server-side on every route)

| Action | Sales | Support | Super admin |
|---|---|---|---|
| Read partners, users, activity, operator roster | ✓ | ✓ | ✓ |
| Create partner, edit profile, record subscription | ✓ | | ✓ |
| Suspend / resume workspace | ✓ | | ✓ |
| Add replacement entity admin (OD-31 recovery) | | ✓ | ✓ |
| Customer user actions (S49: deactivate, reactivate, sign out everywhere, reset link) | | ✓ | ✓ |
| Add operator, change role, disable/enable, resend operator setup link | | | ✓ |
| Request / approve super admin promotion | | | ✓ |

Wrong role → 403 `operator_role_forbidden`. The suspend/resume and recovery-admin placements are defaults recorded as OD-36.

## Rules
- **New accounts only.** Adding an operator creates a new passwordless Identity account plus `user_accounts` row plus roster row, and returns a one-time setup link (72 h), exactly like the S47 first-admin path. An email that already has an account → 409 `account_exists`. A customer user can never become an operator; the M57 membership trigger already rejects the reverse.
- **MFA before access.** Unchanged: `OperatorGate` returns `operator_mfa_required` until the new operator enrols a second factor.
- **Created as Sales or Support only.** `SUPER_ADMIN` is never accepted on create; it is reachable only through an approved promotion.
- **No self-actions.** An operator cannot change their own role, disable themselves, request their own promotion or approve a request they made. → 403 `operator_self_action_forbidden`.
- **Last super admin.** Demoting or disabling the last ACTIVE super admin → 409 `last_super_admin`. Checked under `pg_advisory_xact_lock(hashtextextended('operator-roster', 0))`, taken by every roster write.
- **Promotion needs a second person.** Super admin A requests promotion of operator X with a reason. Super admin B (B ≠ A, B ≠ X) approves with step-up and a reason. Approval sets X to `SUPER_ADMIN` and `ACTIVE` in the same transaction. Requests expire after 7 days. One PENDING request per target. A or any super admin may reject; A may cancel.
- **Re-enabling a disabled super admin** counts as a promotion: direct enable → 409 `super_admin_approval_required`.
- **Demotion and disable are direct** (one super admin, reason, step-up). Disable revokes the target's live sessions and live setup tokens in the same transaction.
- **Every action** needs CSRF, recent step-up, a reason (1–500), one transaction and an operator audit event (`OPERATOR_CREATED`, `OPERATOR_ROLE_CHANGED`, `OPERATOR_DISABLED`, `OPERATOR_ENABLED`, `OPERATOR_SETUP_LINK_ISSUED`, `SUPER_ADMIN_REQUESTED`, `SUPER_ADMIN_APPROVED`, `SUPER_ADMIN_REJECTED`, `SUPER_ADMIN_CANCELLED`). Optimistic concurrency on the roster row through `expectedVersion` → 409 `concurrency_conflict`.
- **CLI.** `--create-operator` gains `--role SALES|SUPPORT|SUPER_ADMIN` (default `SUPER_ADMIN`: the CLI is the deployment-authority break-glass path). `--disable-operator` keeps working. A second super admin must come from the CLI when only one exists, because a promotion needs two.

## Schema (M61_OperatorRoles)
- `operator.operators.role text NOT NULL CHECK (role IN ('SALES','SUPPORT','SUPER_ADMIN'))`. Existing rows become `SUPER_ADMIN`; they are development and E2E fixtures only, and every current operator already holds every power.
- `operator.super_admin_requests`: `request_id` PK, `target_user_id` FK operators, `requested_by_user_id` FK operators, `reason`, `status` CHECK IN (`PENDING`,`APPROVED`,`REJECTED`,`CANCELLED`), `created_at_utc`, `expires_at_utc`, `decided_by_user_id` NULL, `decided_at_utc` NULL, `decision_reason` NULL, `version`. CHECK `requested_by_user_id <> target_user_id`; CHECK `decided_by_user_id IS DISTINCT FROM requested_by_user_id` when status is `APPROVED`; partial unique index on `target_user_id WHERE status = 'PENDING'`. No DELETE grant; UPDATE column-only on (`status`, `decided_by_user_id`, `decided_at_utc`, `decision_reason`, `version`).
- `operator.current_operator_role()`: reviewed `SECURITY DEFINER` helper, same hardening as `operator.is_operator` (owner `athera_migrator`, `search_path = pg_catalog`, PUBLIC revoked, execute only to `athera_operator`). It returns the actor's role when the actor is ACTIVE, else NULL. It is needed because roster policies cannot query `operator.operators` under its own RLS without recursion.
- `athera_operator` privileges, all behind policies on `operator.current_operator_role()`:
  - SELECT the whole roster when the role is not NULL. This replaces the own-row policy and fixes a gap found while designing: `GET /api/operator/operators` and the account-owner name on partner pages currently see only the signed-in operator's own row.
  - INSERT on `operator.operators` only when the role is `SUPER_ADMIN` and the new row's `role <> 'SUPER_ADMIN'`.
  - UPDATE (`role`, `status`, `disabled_at_utc`, `version`) on `operator.operators` only when the role is `SUPER_ADMIN`.
  - SELECT/INSERT/UPDATE (column-only) on `operator.super_admin_requests` with the same super admin check.
- **Promotion trigger** on `operator.operators` (BEFORE UPDATE): if a row becomes ACTIVE `SUPER_ADMIN` (role changed to it, or status changed to ACTIVE while it holds it), a row in `super_admin_requests` must exist for that target with status `APPROVED`, `decided_by_user_id = platform.current_actor_user_id()` and `decided_at_utc = now()` (the current transaction). Otherwise it raises. The rule applies only when `current_user = 'athera_operator'`; the CLI under `athera_migrator` stays the break-glass path. So even a buggy endpoint cannot promote without a second person's recorded approval.
- Allow-list sweep updated exactly; down/up/up verified.

The Sales/Support split for partner and customer-user actions is enforced in the application (an endpoint filter), not in database policies. Rewriting every S47–S49 policy per role is out of scope; database enforcement covers the escalation-critical surface (roster and promotion). Recorded in the ADR.

## API
- `GET /api/operator/operators`: roster of all operators (ACTIVE and DISABLED) with role, status, MFA enrolled, last sign-in, created at/by, `version`, plus PENDING super admin requests. The S47 account-owner picker keeps using it, filtered to ACTIVE client-side.
- `POST /api/operator/operators` `{email, displayName, role: SALES|SUPPORT, reason}` → 201 `{userId, setupLink, expiresAt}`; the link is shown once.
- `POST /api/operator/operators/{userId}/role` `{role: SALES|SUPPORT, expectedVersion, reason}`. `SUPER_ADMIN` → 400; use a promotion request.
- `POST /api/operator/operators/{userId}/disable` and `/enable` `{expectedVersion, reason}`.
- `POST /api/operator/operators/{userId}/setup-link` `{reason}`: new SETUP token, revoking other live tokens; 409 `account_inactive` when the operator is DISABLED.
- `POST /api/operator/operators/{userId}/super-admin-requests` `{reason}` → 201.
- `POST /api/operator/super-admin-requests/{requestId}/approve|reject|cancel` `{reason}`. Expired or decided → 409 `request_not_pending`.
- `GET /api/auth/me` gains `operatorRole` (null for non-operators) so the shell can hide actions; the server still decides.
- `RequireOperatorRole(params string[] roles)` endpoint filter after `RequireOperator()`, applied to every S47–S50 mutation per the matrix.

## UI
- New nav item **Team** (`/operator/team`): roster table (name, email, role, status, MFA, last sign-in) and a "Pending approvals" panel with Approve/Reject (hidden for the requester).
- Super admins see **Add operator** (form → the one-time link with a copy button, then masked) and per-row actions: change role, disable/enable, new setup link, request super admin.
- Sales and Support see the roster read-only. Buttons on partner and user pages are hidden when the role lacks the action.
- EN + ID copy and 390 px mobile layout, same patterns as S47–S49.

## Tests
- **Integration (real PG, real roles):**
  - the role matrix per endpoint (each role allowed or 403);
  - create operator: happy path, existing email 409, `SUPER_ADMIN` on create 400, Sales/Support caller 403;
  - self-actions 403;
  - last super admin on demote and on disable, with two concurrent demotions of the only two super admins → exactly one succeeds;
  - promotion: requester cannot approve, target cannot approve, expiry, duplicate pending 409, approval applies the role, concurrent double-approve → one winner;
  - re-enable of a disabled super admin needs approval;
  - disable revokes sessions and tokens, and the disabled operator's next request gets 403;
  - **database-level:** under `athera_operator` with a Sales actor the roster INSERT/UPDATE is denied; an UPDATE to `SUPER_ADMIN` without an approved request in the transaction raises;
  - allow-list sweep; M61 down/up/up; CLI `--role`.
- **Unit:** role matrix table, input validation.
- **Vitest:** Team page states and role-based button visibility.
- **Chromium (fresh DB):** a super admin adds a Sales operator and the link is masked after copy; the new operator sets a password, enrols MFA, sees Team read-only and cannot reach customer-user actions; promotion request then approval by a second CLI-created super admin; 390 px layout.
- Existing S46–S49 targeted suites rerun (their fixtures become `SUPER_ADMIN` through the migration).

## Owner-only decisions
- **OD-36:** placement of suspend/resume (default Sales + Super admin) and of the recovery admin (default Support + Super admin).
- **OD-37:** whether suspend/resume or operator disable should also need a second person (default no; logged and reversible).
