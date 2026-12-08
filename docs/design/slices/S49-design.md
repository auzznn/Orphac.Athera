# S49 — Operator user account actions

Status: implemented per ATH-OPERATOR-SLICES-004. Final operator slice.

## Scope
Four operator mutations on customer user accounts, all behind operator gate + MFA + CSRF + step-up + `reason` (1–500):

| Endpoint | Effect |
|---|---|
| `POST /api/operator/users/{userId}/deactivate` | `user_accounts.is_active=false` (conditional UPDATE; already inactive → 200 `{changed:false}`, no writes), revoke all live sessions, revoke all live setup tokens |
| `POST /api/operator/users/{userId}/reactivate` | `is_active=true`; sessions stay revoked, grants/memberships untouched |
| `POST /api/operator/users/{userId}/revoke-sessions` | revoke all live sessions, return count |
| `POST /api/operator/users/{userId}/setup-link` | issue RESET token (24h), revoking other live tokens; link shown once; 409 `account_inactive` when the account is inactive |

## Target rules
- 404 `user_not_found` when the account does not exist.
- 403 `operator_target_forbidden` when the target is an operator (includes self): operator accounts are managed only by the CLI, never through the console.

## Evidence per change
- Operator audit row (event type per action, reason, ip, user agent, session).
- `audit.account_security_events` row for the target user — visible in their own Activity panel: `DEACTIVATED_BY_ORPHAC`, `REACTIVATED_BY_ORPHAC`, `SESSIONS_REVOKED_BY_ORPHAC`, `RESET_LINK_ISSUED_BY_ORPHAC` (all ≤ 48 chars; profile ActivityPanel gets plain EN+ID labels).
- Tenant `audit.audit_events` row in each tenant where the user is an ACTIVE member (lowest-code entity), per OD-33 — customers see operator actions on their users.

## Redemption
RESET redemption reuses the S47 account-setup path unchanged: reset password with Identity validators, `EmailConfirmed=true`, security stamp update, all sessions revoked, `PASSWORD_RESET_COMPLETED` event. **MFA enrollment is not cleared** — after reset the user still needs their second factor; the copy states this on the reset page.

## Migration M60_OperatorUserActions
- `athera_operator` gains `UPDATE(is_active, updated_at_utc, version)` on `identity.user_accounts`, `UPDATE(revoked_at)` on `identity.user_sessions`, `INSERT` on `audit.account_security_events`, each behind active-operator RLS policies (`operator.current_operator_is_active()`). The token `UPDATE(revoked_at_utc)` grant exists since M58.
- Allow-list sweep updated exactly; down/up/up verified.

## Security notes
- Deactivation takes effect immediately: sessions are revoked in the same transaction and sign-in is blocked by the existing `IsActive` login check.
- `user_sessions.revoked_at` write uses one UPDATE over live rows; the count is the rows affected.
- No tenant data is read or written beyond the audit rows; no price/commercial data involved.
