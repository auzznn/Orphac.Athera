# S49 UAT — User account actions (operator console)

Prerequisites: fresh database, operator console enabled, one operator with MFA enrolled, web + API running.

## 1. Deactivate signs the user out everywhere
1. As the operator, open `/operator/users`, find a customer user, open the detail.
2. Press **Deactivate account**, write a reason, confirm (step-up with password if asked).
3. Expected: notice "Account deactivated"; the detail now shows the inactive badge.
4. In the customer's browser: any navigation lands on `/login`; signing in with the correct password fails.
5. The customer's profile activity (after reactivation) shows "Account deactivated by Orphac".

## 2. Idempotent deactivate
1. Deactivate the same account again.
2. Expected: the call succeeds but reports nothing changed; no extra audit rows.

## 3. Reactivate
1. Press **Reactivate account**, reason, confirm.
2. Expected: the customer can sign in again with the same password; old sessions stay dead.

## 4. Sign out everywhere
1. With the customer signed in on two devices, press **Sign out everywhere**, reason, confirm.
2. Expected: the notice reports the number of sessions ended; both devices land on login; the account itself stays active.

## 5. Reset link
1. Press **Send reset link**, reason, confirm.
2. Expected: a once-only receipt shows the link masked (`#token=••••••••••`) with a copy button; the page states the authenticator is not cleared.
3. The customer opens the link, sets a new password; the old password no longer signs in, the new one does.
4. Issuing a second link invalidates the first; deactivating the account invalidates outstanding links; a deactivated account cannot receive a link (409).

## 6. Operator target protection
1. Open an operator account in the user directory.
2. Expected: the actions area is replaced by the explanation that operator accounts are managed only through the deployment CLI. API calls targeting an operator return 403 `operator_target_forbidden`.

## 7. Tenant-visible evidence
1. After any action, the tenant audit log (lowest-code entity) carries one `OPERATOR_USER_*` row per tenant where the user is an active member, and the operator activity feed carries the matching `USER_*` row with the reason.
