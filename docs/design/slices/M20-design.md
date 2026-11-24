# M20 - Account security settings

Extend the existing account profile. Keep profile and language preferences as the default view. Add Authentication, Sessions & Devices, and Security Activity in the same shell. These are account settings: no tenant, legal entity, or target user selector is accepted.

## Authentication

ASP.NET Core Identity owns password verification, change-email tokens, authenticator keys, single-use recovery codes and WebAuthn. Require a validated, recently elevated M19 session and CSRF on every settings mutation. A completed step-up never automatically submits the original action.

- **Password:** require the current password as well as recent authentication. Invalidate other sessions; preserve the initiating browser only after the change commits.
- **Email:** send a revocation proof to the old mailbox and an Identity confirmation proof to the new one. Do not change the sign-in email on request. Confirmation and revocation are explicit, authenticated POSTs. The former mailbox can cancel a pending change or reverse a just-confirmed one during its revocation window. Tokens must not appear in URLs, HTTP responses, audit rows or logs. If mail delivery is unavailable, fail closed. This is not an unauthenticated account-recovery service.
- **Authenticator:** keep the working TOTP key until the user proves the replacement. Disable and completed replacement invalidate old recovery codes and other sessions. Generating recovery codes replaces the entire set. Show fresh codes once; do not cache or persist them in the browser. Recovery sign-in requires the password-verified pending login and does not count as authenticator proof for privileged approvals.
- **Passkeys:** reuse the M19 user-verified registration and assertion ceremonies, explicitly select Identity schema Version3 and preserve existing credentials. Only the owner can enumerate or remove their registered passkeys.

## Devices and activity

The devices tab reads active sessions from `GET /api/auth/sessions`, marks the current session, and confirms before revoking a session or all others. Device labels are descriptions derived from the user agent, not proof of device identity. The activity tab reads the existing bounded `GET /api/auth/security-events` feed; it cannot post, edit or delete events. Both endpoints retain forced, transaction-local actor RLS.

## Verification and authority

Verify password rotation, wrong-account and replayed mail proofs, cancellation after confirmation, failed delivery, safe TOTP replacement, recovery-code replay, owner-only passkeys and fresh step-up. Use synthetic identities and a capturing mail transport; never send to real recipients during verification. Check actual PostgreSQL roles and real browser WebAuthn on a disposable instance. Preserve the existing profile/language flow and verify layout and keyboard navigation at desktop and mobile widths.

Production mail delivery requires an operator-configured relay. No deployment, external mail transmission or Product Owner acceptance is part of this slice.
