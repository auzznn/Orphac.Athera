# S50 UAT — Operator roles and team management

## Scope
Operator roles (SALES, SUPPORT, SUPER_ADMIN), the team-management console page, super-admin promotion approvals, and the application of the role matrix to every S47–S49 mutation.

## What was verified
1. Role matrix on real PostgreSQL with the real low-privileged `athera_operator` role:
   - Sales can create/edit partners, record subscription terms, suspend/resume workspaces; cannot use recovery admin or customer-user actions; cannot manage the team.
   - Support can use recovery admin and customer-user actions; cannot create partners or manage the team.
   - Reads stay open to every active operator role.
2. Team management (super admin only):
   - Create operator issues a once-only masked setup link; existing email → 409 `account_exists`; SUPER_ADMIN on create → 400.
   - Self-actions forbidden (403 `operator_self_action_forbidden`).
   - Parallel demotions of the only two super admins: exactly one wins, loser sees 409 `last_super_admin`.
   - Promotion: requester and target cannot approve; second super admin approves; duplicate pending → 409; expired request cannot be approved; parallel double-approve yields exactly one winner.
   - Re-enabling a disabled super admin requires the approved-request path (409 `super_admin_approval_required` on direct enable).
   - Disable revokes all live sessions and setup tokens immediately.
3. Database-level denials under `athera_operator`: roster INSERT/UPDATE denied for non-super-admin actors; direct UPDATE to SUPER_ADMIN without an approved same-transaction request raises; the promotion trigger keys on `session_user` inside SECURITY DEFINER.
4. M61 down/up/up restores the schema cleanly; exact-match allow-list sweep updated.
5. CLI `--create-operator ... --role SALES` creates the operator with the given role (verified against scratch database `athera_s50dbg`).
6. Web: team page roster, add-operator receipt masked in the DOM, role-based hiding (team page actions SUPER_ADMIN-only; partner mutations hidden for Support; user actions hidden for Sales), EN+ID copy, 390px mobile without horizontal overflow.

## Known limitations
- The promotion concurrency tests are inherently racy in timing; both the winner and loser outcomes are asserted, and the advisory lock plus claim-first UPDATE make the database outcome deterministic.
