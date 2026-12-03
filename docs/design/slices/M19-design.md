# M19 - Server-side sessions, MFA and step-up

**Owner:** Identity owns credentials and sessions; Audit owns security events.
Procurement, Sales and Administration consume session evidence. No change to financial posting or four-eyes policy. Product Owner acceptance pending.

## Sign-in and elevation

`password -> [short-lived pending TOTP cookie] -> application session -> explicit step-up`

- Identity is the only credential authority. An MFA-enabled account never receives an application session after password alone, even if its authenticator key is unavailable. The pending cookie binds the user and a random nonce to a five-minute, stamp-bound `identity.login_challenges` row. One successful `POST /api/auth/mfa/challenge` consumes the row and issues the session in the same transaction. Incorrect codes count toward Identity lockout.
- The protected application cookie carries a handle, not the authentication ticket. `PostgresTicketStore` obtains the actor from the protected handle, sets transaction-local `app.actor_user_id`, and retrieves only a live, owned session. Absolute life is 12 hours; idle life is 30 minutes, capped by absolute expiry. Renewal cannot revive an expired or revoked row. Password-only sessions start with `amr=["pwd"]`; completed two-factor login records `["pwd","mfa"]`. Enrollment status is not proof.
- `POST /api/auth/step-up` verifies a password, an enrolled TOTP, or a user-verified WebAuthn assertion. Success updates only this session's `auth_time` and `sudo_until` (five minutes, capped by absolute expiry). Ordinary requests never extend sudo. Registration and assertion state is single-use, expiring and tied to the session, user, operation and configured relying party. Registration and both MFA enrollment mutations require recent authentication.
- `RequireRecentAuth` also gates direct grants, member suspension/revocation, bank account upsert, payment release, and session revocation. It supplements CSRF, permission, entity scope and independent approval checks. Sensitive mutations are not retried automatically by the browser.
- Approval checks and recorded decision evidence use the same active row's `amr` inside the existing entity transaction. No request DTO can supply a trusted session identifier or MFA flag.

## Settings API and data boundaries

| Endpoint | Authority |
| --- | --- |
| `GET /api/auth/sessions`, `GET /api/auth/security-events` | Current actor only; bounded metadata, never tickets, keys or codes |
| `DELETE /api/auth/sessions/{sessionId}`, `POST /api/auth/sessions/revoke-others` | Current actor + recent authentication |
| `POST /api/auth/passkeys/register/options`, `POST /api/auth/passkeys/register` | Current actor + recent authentication; native Identity attestation |
| `POST /api/auth/step-up/passkey/options` | Current actor; starts an assertion but grants no authority |

M19 follows M17 (S18 had no migration). Sessions, MFA challenges, Identity tokens, passkeys and security events have forced actor-scoped RLS. Login failures for known accounts remain actor-owned security events. Attempts for identifiers that do not resolve to an account emit only an untagged aggregate metric and never create append-only audit rows. The runtime may insert and select its actor's events, not update or delete them. A trigger rejects update/delete even by the migration role in normal DML. An administrator who controls PostgreSQL is outside this guarantee.

M53 adds `identity.login_throttles`, with forced actor-scoped RLS and an `athera_app` grant limited to CRUD. Five consecutive failed passwords pause that account for one minute, with exponential delay capped at five minutes. A successful password verification, including an MFA-required result, clears the row. Remote password failures do not update Identity lockout fields, preserving administrator-set `LockoutEnd` behavior for live sessions.

Identity token ciphertext is bound to user, provider and token name. The protected session ticket is bound to user and session. Data Protection uses a persistent, certificate-wrapped key ring shared between replicas. `AtheraPasswordHasher` uses Argon2id v19 (64 MiB, three iterations, parallelism one); successful legacy Identity verification requests rehash, never a plaintext reset.

## Deployment and limits

Follow [the cutover runbook](../../runbooks/LOCAL_AND_STAGING_OPERATIONS_RUNBOOK.md#7-data-protection-key-ring-m19). Prepare the wrapping certificate and ring before sealing existing authenticator secrets. Legacy cookies require a new login. Back up the ring, the certificate/private key and the database; absence of one cannot be repaired with the others.

An active, copied cookie remains a bearer credential until expiry, revocation, or a security-stamp change; M21 later adds handle rotation and reuse detection on top. M19 is not a rotating-token reuse detector, tenant-wide MFA mandate, recovery-code UI, or passkey-first login. No AI tools or policies are introduced.
