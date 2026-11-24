# M21 — Session handle rotation

## Intent

A session id embedded in a sealed cookie is a bearer handle. After any
credential or privilege change (step-up, MFA enrollment/reset/disable,
password/email/passkey changes, recovery-code issuance) the old handle must
become permanently powerless so a copied cookie cannot ride the privilege
upgrade. Rotation replaces the session row atomically instead of renewing the
same sid.

## Mechanism

- `identity.user_sessions` gains `retired_at` and `replaced_by_session_id`
  (additive nullable columns, no backfill).
- A sign-in-only cookie scheme `Athera.SessionRotation` shares the application
  scheme's cookie name, ticket protector and `ITicketStore`. Its
  `RotationCookieManager` never reads request cookies and cannot delete
  cookies, and queues the response `Set-Cookie` onto the ambient actor
  transaction's post-commit hook — a rolled-back mutation never publishes a
  handle.
- `PostgresTicketStore.StoreAsync` on the rotation scheme requires an ambient
  actor scope matching the validated session and retires + clones the live row
  in one guarded `UPDATE … RETURNING … INSERT SELECT` statement, preserving
  `created_at`/`absolute_expiry`/`auth_time`/`amr`/`sudo_until`/ip/UA. Passkey
  ceremony state is not carried over. Any failure throws
  `SessionRotationException`, rolling back the endpoint transaction; callers
  map it to `401 session_expired`.
- Application-scheme sliding renewal is disabled and the validate-principal
  chain forces `ShouldRenew=false`: a slow parallel request can no longer
  append a cookie for a retired sid over the rotated replacement. The row
  itself enforces idle expiry.

## Reuse detection

`RetrieveAsync` classifies by when the handle was actually presented to
PostgreSQL: one statement reads the live row via its guarded
`UPDATE … RETURNING` or, in the same READ COMMITTED snapshot, an
unconsumed unexpired tombstone marked `replay`. A retirement committed while
the statement waited on the session row lock is invisible to the snapshot —
that request just gets 401. Only a tombstone already committed at snapshot
time is theft: under the account row lock it revokes every remaining handle
for the user (consuming the tombstone) and appends `SESSION_REUSE_DETECTED`.
Replaying the same stale cookie afterwards finds an already-consumed
tombstone and only returns 401, so it cannot wipe a later fresh login.
Residual edge: a tab whose old request first reaches the database after the
rotation commits still counts as replay — even if the browser has not yet
seen the `Set-Cookie` — and that user is signed out by design.

## Guards

Every reader/writer of `identity.user_sessions` now requires
`revoked_at IS NULL AND retired_at IS NULL` for live-row semantics; the
session list hides tombstones, and revoke/revoke-others only touch live rows.

## Rollout

- Stop old writers before deploying: pre-M21 servers must not write session
  rows once rotation is live, and a mixed fleet is not acceptable. Cookies
  issued before rotation are unaffected — only a handle whose row was
  actually retired counts as reuse.
- Schema is additive: the migration only adds two nullable columns; existing
  rows behave as never-rotated sessions.
- No migration is run outside the scratch environment during development.
