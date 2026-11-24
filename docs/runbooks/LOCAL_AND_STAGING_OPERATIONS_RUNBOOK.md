# Orphac Athera — Local & Staging Operations Runbook (MVP Release Candidate)

> [!IMPORTANT]
> This runbook governs local verification and staging rehearsal only. **Production deployment requires explicit Product Owner sign-off** on the Four-Pillar Acceptance Packet and resolution of open policy decisions (`OD-01`–`OD-13`).

## 1. Architecture & Runtime Topology
- **Web Frontend:** Next.js 16.4.6 (`apps/web`, port `3200`) proxying `/api/*` same-origin to the ASP.NET Core 10 API. Zero browser-stored auth tokens; `HttpOnly` session cookie + `X-CSRF-Token` on all mutations.
- **Backend API:** ASP.NET Core 10 modular monolith (`src/Orphac.Athera.Api`, port `5200`), ASP.NET Core Identity credential authority, OpenAPI v1 contract (`docs/contracts/openapi.v1.json`).
- **Database:** PostgreSQL 18 (`127.0.0.1:55433/athera_dev` locally), partitioned by 19 module-owned schemas (`platform`, `identity`, `approval`, `audit`, `integration`, `partners`, `catalog`, `gl`, `tax`, `procurement`, `inventory`, `quality`, `ap`, `cash`, `sales`, `fulfillment`, `billing`, `ar`, `documents`).
- **Database Principals:**
  - `athera_migrator`: DDL/migration owner used **only** during `--migrate` and `--seed-demo`; not for backup or restore.
  - `athera_app`: least-privilege runtime role (`NOSUPERUSER`, `NOBYPASSRLS`, owns zero tables), restricted by `ENABLE` + `FORCE ROW LEVEL SECURITY` (`tenant_id = platform.current_tenant_id()`).

## 2. Startup & Health Verification
```bash
# Disposable loopback instance and local-only bootstrap defaults; never use on staging.
./scripts/dev/bootstrap-postgres.sh
# Run scripts/dev/dp-setup.sh once and export the three settings it prints (section 7).
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__Runtime='Host=127.0.0.1;Port=55433;Database=athera_dev;Username=athera_app;Password=athera_dev_local_app_pw'
ConnectionStrings__Migrator='Host=127.0.0.1;Port=55433;Database=athera_dev;Username=athera_migrator;Password=athera_dev_local_migrator_pw' \
ATHERA_DEMO_PASSWORD='AtheraDemo!2026' dotnet run --project src/Orphac.Athera.Api -- --migrate --seed-demo
dotnet run --project src/Orphac.Athera.Api --no-launch-profile
# New terminal: curl -fsS http://127.0.0.1:5200/api/health
# New terminal: npm --prefix apps/web ci && npm --prefix apps/web run build && npm --prefix apps/web run start
```

## 3. Backup & Restore Procedure (PostgreSQL 18)
> [!NOTE]
> Because every tenant-scoped table enforces `FORCE ROW LEVEL SECURITY`, even the table owner (`athera_migrator`) is subject to RLS during `COPY`/`pg_dump`. Backups and restores must therefore run under a dedicated `BYPASSRLS` backup principal (`athera_dev_admin` in local dev, or a dedicated read-only `BYPASSRLS` backup role in staging/production).

```bash
# Backup (custom compressed archive)
archive="athera_backup_$(date +%Y%m%d_%H%M%S).dump"
pg_dump -h 127.0.0.1 -p 55433 -U athera_dev_admin -Fc -f "$archive" athera_dev

# Restore into clean target database
createdb -h 127.0.0.1 -p 55433 -U athera_dev_admin -O athera_migrator athera_restore
pg_restore -h 127.0.0.1 -p 55433 -U athera_dev_admin -d athera_restore "$archive"

# Post-restore integrity verification
psql -h 127.0.0.1 -p 55433 -U athera_dev_admin -d athera_restore -c \
  "SELECT COUNT(*) AS forced_rls_tables FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace JOIN pg_attribute a ON a.attrelid = c.oid AND a.attname = 'tenant_id' AND NOT a.attisdropped WHERE c.relkind='r' AND n.nspname NOT IN ('pg_catalog','information_schema','public') AND c.relrowsecurity AND c.relforcerowsecurity;"
```

## 4. Migration Rollback & Forward Plan
- Every EF Core migration (`M00`–`M17`) implements an explicit reversible `Down()` method that drops triggers, functions, and policies cleanly before dropping tables.

> [!WARNING]
> `M17` Down drops `documents`. Rehearse only on an explicitly disposable restored copy. `AtheraDbContextFactory` falls back to `athera_dev` when `ConnectionStrings__Migrator` is unset. For both commands below, supply `--connection "$RESTORED_DB_MIGRATOR"` with the exact restored database and local migrator credentials; never run on the source database.

- Example rollback of latest slice (`M17 -> M16`) and reapply (`M16 -> M17`):
```bash
: "${RESTORED_DB_MIGRATOR:?Set to the disposable restored database only}"

dotnet ef database update 20261119011903_M16_PeriodCloseAuditAndReconciliation \
  --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api \
  --connection "$RESTORED_DB_MIGRATOR"

dotnet ef database update \
  --project src/Orphac.Athera.Modules --startup-project src/Orphac.Athera.Api \
  --connection "$RESTORED_DB_MIGRATOR"
```

## 5. Incident Recovery & Outbox Diagnostics
- **Failed Integration Outbox Messages:** Operators with `finance.config.manage` can inspect `/w/{tenantId}/{entityId}/documents` (`Pengecualian & Outbox` tab) and click `Coba Ulang` (`POST /documents/outbox/{messageId}/retry`) to requeue `FAILED` entries to `PENDING` with an immutable audit trail. Retry only requeues; it does not drain the queue. Due `PENDING` messages are actually processed by the authorized admin dispatch (`POST /admin/outbox/dispatch`) or the next tenant signal — there is no scheduled sweep.
- **Control Account Variance:** Open `/w/{tenantId}/{entityId}/reports` to inspect all 5 control accounts (`1120`, `1200`, `1300`, `2110 GRNI`, `2100 AP`), drill down to individual GL journals, and post compensating reversing entries rather than editing posted facts.

## 6. Staging-to-Production Rollout Proposal (Requires Owner Authorization)
1. Product Owner reviews & signs `docs/evidence/S18/PO-FOUR-PILLAR-ACCEPTANCE-PACKET.md` and resolves `OD-01`–`OD-13` (`docs/decisions/ATH-CR-001`–`ATH-CR-015`).
2. Provision dedicated managed PostgreSQL 18 instance with distinct `athera_migrator` / `athera_app` credentials stored in a secret manager, TLS (`sslmode=require`), and automated daily WAL/base backups.
3. Configure strong production `Security:DocumentDownloadSigningKey`, ASP.NET Core DataProtection key ring persistence, and strict HTTPS cookies (`SameSite=Lax; Secure; HttpOnly`).
4. Execute dry-run cutover of opening balances (`OD-11`) in staging and verify 5/5 control accounts reconcile with 0.00 variance. Use the same signed release artifacts and the cutover below for staging and, only if authorized, production.

### M21 cutover: no mixed versions

Run these gates in order. Pre-M21 APIs do not recognize retired session handles; a rolling restart or automatic rollback to an older API is unsafe even though the schema change is additive.

1. **Quiesce.** Enable a `503` maintenance response at public ingress. Drain outstanding requests, suspend automatic restarts/scaling of the old release, and scale **all .NET 10 API replicas to `0`**. Verify zero running API instances and no old writer can reconnect. Keep maintenance enabled through the smoke test.
2. **Migrate offline.** Verify the target database and backup, the M19 starting schema, and that M21 is the only pending migration for this release. From the API image built at `aee37c4`, run one migration job with `--migrate` only, the `athera_migrator` credential and the environment's existing Data Protection ring. Do not seed. Require exit `0` and run both read-only checks against the same database:

   ```sql
   SELECT "MigrationId" FROM identity.__ef_migrations_history
   WHERE "MigrationId" = '20261124131756_M21_SessionHandleRotation';

   SELECT column_name, data_type, is_nullable
   FROM information_schema.columns
   WHERE table_schema = 'identity' AND table_name = 'user_sessions'
     AND column_name IN ('retired_at', 'replaced_by_session_id')
   ORDER BY column_name;
   ```

   Require one matching history row and exactly two column rows: `replaced_by_session_id | uuid | YES` and `retired_at | timestamp with time zone | YES`. Do not start the services on a mismatch.
3. **Start the matched pair.** Replace the old Next.js containers and start the Next.js and API containers together as one release, both built from `aee37c4`. Check both image digests against the release manifest and readiness of both services. The API must use `athera_app`, not the migration credential. Only the new pair may receive the operator's smoke traffic.
4. **Run one sequential smoke through the HTTPS Next.js origin**, not directly against .NET. Use one cookie jar, valid CSRF tokens on mutations, and an approved synthetic account with a disposable registered passkey and an independent sign-in method. Never use an employee's credential or record cookie, token, or passkey values.
   - Log in normally (complete MFA if required). `GET /api/auth/sessions` must return `200` with one `isCurrent` row. Note its `sessionId` in memory.
   - `POST /api/auth/step-up` with valid proof. Wait for `200` and `elevated: true`, then fetch sessions again. The current `sessionId` must differ. **Do not replay the old cookie**; replay signs out all sessions for that account.
   - Within the elevation window, `DELETE /api/auth/passkeys/{id}` for **only the designated disposable passkey**. Require `204`, zero response-body bytes, `Cache-Control: no-store` and a replacement `athera.session` cookie applied by the client. With that same jar, `GET /api/auth/passkeys` must return `200` and omit the removed key. This checks both the committed mutation and cookie forwarding through the BFF.
5. **Reopen or hold.** Reopen public ingress only after all gates pass; resume scaling only for the new release. On failure keep maintenance active and escalate. Do not retry a credential mutation blindly, start a pre-M21 API against rotated sessions, or run a `Down` migration as an automatic rollback.

## 7. Data Protection Key Ring (M19)

Sessions, sealed Identity tokens and cookies depend on the ASP.NET Core Data
Protection ring (`SetApplicationName("Orphac.Athera")`, filesystem persistence
wrapped by an RSA certificate). There is no unencrypted fallback.

- **Local development:** run `scripts/dev/dp-setup.sh` once; it provisions a
  private self-signed RSA PFX and a separate ring under `~/.athera/dp` (one-time
  `umask 077`, never overwrites existing files) and prints the
  `Security__DataProtection__*` exports. Only `--export-openapi` may run
  without them (ephemeral in-memory ring, no traffic/DB).
- **Staging/production:** provision an RSA certificate (CA- or org-issued)
  with an accessible private key in the secret store; point
  `Security:DataProtection:KeyRingPath` at durable, backed-up storage shared by
  every API instance — all instances must share the same ring and wrapping
  certificate, or sessions and sealed tokens will not decrypt.
- **Certificate backup:** losing the wrapping certificate makes every sealed
  token and outstanding session unreadable (fail-closed logout). Back up the
  PFX alongside database backups; the password stays in the secret store.
- **Rotation:** deploy the previous PFX and password as
  `Security__DataProtection__DecryptionCertificates__0__Path` / `__0__Password`
  alongside the new active certificate on every replica and maintenance host.
  Retain the old private keys while any dependent ticket, authenticator
  secret or backup is in use. Switching the wrapping certificate alone does
  not re-encrypt existing database values.
- **Rollout order with legacy data:** quiesce writers, take a backup, run
  `dotnet run --project src/Orphac.Athera.Api -- --protect-identity-tokens`
  with migrator credentials and the durable ring (locks
  `identity.asp_net_user_tokens`, validates existing `dp1:` envelopes, seals
  legacy values; idempotent, prints counts only), then apply M19 — the
  migration refuses unprotected token rows. Pre-M19 session cookies die
  cleanly and users re-authenticate.
- **Staging modes:** a throwaway per-environment ring + self-signed cert is
  acceptable for staging rehearsal; production shares one durable ring across
  replicas. Never reuse a plaintext key XML directory — startup refuses it.
- **WebAuthn:** set `Security__Passkeys__Origin` to the browser's exact HTTPS
  origin, not the API upstream. HTTP loopback is accepted only in Development
  or Testing. Without an origin the passkey endpoints are unavailable; TOTP
  and password verification still work.
- **IP attribution:** the gateway must strip incoming `X-Forwarded-For` and
  `X-Athera-Ingress-Secret`, then set the verified single client IP and its
  server-side shared secret (`ATHERA_INGRESS_SECRET` on Next.js). The BFF
  never forwards the secret. Configure `Security__TrustedProxyAddresses` with
  the BFF peer addresses (comma-separated) and prevent direct public access
  to the API. Without trusted forwarding, audit records identify the transport
  peer, not necessarily the browser.

## 8. Account security settings (M20)

The Authentication tab uses SMTP only for email changes. Supply
`Security__AccountMail__SmtpHost`, `Security__AccountMail__SmtpPort` (default
`587`) and `Security__AccountMail__FromAddress` on the API. Where the relay
requires authentication, inject `Security__AccountMail__SmtpUsername` and
`Security__AccountMail__SmtpPassword` from the secret store. The relay must
support STARTTLS and have a certificate trusted by the API host. Never put
these settings in `NEXT_PUBLIC_*`. An unavailable mail channel must leave
the sign-in address unchanged; other account tabs do not depend on SMTP.

The old inbox receives the revocation code, and the requested inbox receives
a different confirmation code. Neither email changes the account by being
opened. Sign in, open **Profile → Authentication**, verify when prompted,
then enter the appropriate code. If the old address has already changed,
use the current sign-in address. A user who has lost all sign-in factors
needs operator-assisted recovery; these forms do not bypass authentication.
Do not ask support personnel to collect codes, TOTP keys or passwords.

Use a capturing test mailer for automated checks. A real delivery rehearsal
needs explicit operator approval and controlled mailboxes; a passing fake
transport test does not establish that the production relay delivers mail.
