# S02 extension evidence — local development operator console

**Status:** CODE_COMPLETE, focused ENGINEERING_PASS, Product Owner acceptance pending. This is a local-only development tool, not billing and not production tenant administration.

Implementation: `bc0be96999e771ca8b226b114125a06f014d5bc6`. Focused runs used the local worktree; no full-suite or clean-checkout run is claimed.

## Scope proven

- Dedicated synthetic operator `operator@demo.athera.local` / fixed id `11111111-1111-1111-1111-1111111111d0`, seeded only when Development and `DevConsole:Enabled=true` are both active.
- No ERP entity grants for the operator; authority is exact server-side user id plus capability, not email, browser claims, `admin.manage`, impersonation, or a global reset token.
- Workspace pause/resume uses `platform.tenants.dev_subscription_paused`, a dedicated column update grant, and a pinned-actor/pinned-tenant RLS update policy. Tenant lifecycle status is unchanged.
- Workspace discovery, tenant execution, and invitation acceptance deny paused workspaces for already signed-in users while other workspaces remain available.
- Test-login creation derives server-side synthetic email, restricts alias/display/password/role inputs, creates Identity/profile/membership/approved grants/audit/outbox atomically, and conflicts on duplicates without reusing accounts.
- `/dev-admin` renders only after server authorization and `/me` capability; ordinary users receive a non-sensitive unavailable state. `/workspaces` exposes the console link only for the operator.
- No network/email integration, billing semantics, raw grant editor, production route, or ordinary-admin privilege expansion.

## Verification evidence

See [checks.log](./checks.log) for sanitized command output.

| Check | Result |
|---|---|
| `dotnet test tests/Orphac.Athera.IntegrationTests --filter FullyQualifiedName~DevConsole` | PASS — 5/5 real PostgreSQL tests |
| `dotnet test tests/Orphac.Athera.IntegrationTests --filter FullyQualifiedName~S01TenantIsolationTests` | PASS — 8/8 regression |
| `dotnet run --project src/Orphac.Athera.Api --no-launch-profile -- --export-openapi "$PWD/docs/contracts/openapi.v1.json"` plus `npm --prefix apps/web run api:generate` | PASS — contract/schema generated |
| `npm --prefix apps/web run api:check` | PASS — generated schema parity |
| `npm --prefix apps/web run typecheck` | PASS |
| `npm --prefix apps/web run lint` | PASS |
| `npm --prefix apps/web run build` | PASS — `/dev-admin` built |
| `scripts/dev/e2e-fresh-db.sh --dev-console --grep 'S02 local development console'` | PASS — 1/1 Playwright test using fresh retained PostgreSQL database and two independent browser contexts |
| Desktop/mobile visual evidence | PASS — [desktop.png](./desktop.png), [mobile.png](./mobile.png); mobile 390px overflow assertion false |
| Secret artifact check | PASS — operator password absent from evidence/log artifacts; evidence directory contains no plaintext generated password |
| Ponytail focused review | PASS — [ponytail-review.md](./ponytail-review.md), no findings |
| Review follow-up harness/UI/API checks | PASS — see [checks.log](./checks.log); disposable spare-port E2E passed and non-opt-in run skipped before credential use |

The focused integration tests cover absent routes outside the enabled Development capability, ordinary stepped-up admin denial, unauthenticated/CSRF/recent-proof denial, wrong target and inactive membership denial, invalid/sensitive/duplicate input behavior, real fresh login into exactly the selected entity, pause effects on workspace discovery/direct entity access/pending invitation acceptance, tenant isolation, resume behavior, and RLS actor/tenant enforcement.

## Sandbox used for evidence and Owner review

Owner review database: `athera_e2e_20261127001235_71347` on local PostgreSQL `127.0.0.1:55433`. It is not `athera_dev` and was not shared fixture state.

The operator password is private in:

```sh
$HOME/.athera/dev-console-password
```

Retrieve it locally only when needed:

```sh
cat "$HOME/.athera/dev-console-password"
```

`--prepare-dev-console` creates the file non-destructively when absent; do not overwrite an existing private credential file.

The file is mode `0600`. The runtime API/web processes do not need `ATHERA_DEV_OPERATOR_PASSWORD`; only the one-shot seed process receives it.

## Repeatable local check

```sh
scripts/dev/e2e-fresh-db.sh --dev-console --grep 'S02 local development console'
```

This allocates a new uniquely named retained database, provisions Data Protection material if needed, migrates/seeds demo data with the operator, supplies the operator password only to the seed process, uses the existing web build and starts loopback API/web for Playwright, and tears those test servers down afterward. Do not run it while the Owner is using ports 3200/5200; choose dedicated spare `ATHERA_WEB_PORT`/`ATHERA_API_PORT` and `NEXT_DIST_DIR=.next/devconsole-e2e` for a disposable check. Without `--dev-console`, the script keeps the original non-console seed and the focused spec skips before reading any operator credential. Early iterations exposed and corrected three local harness defects: missing Data Protection bootstrap in the reusable script, an ambiguous Playwright label selector, and a screenshot taken before workspace loading finished. The passing log above is the final real run. Early failed PostgreSQL allocations were left retained and untouched.

## Manual Owner path

1. Open `http://127.0.0.1:3200/login`. Use this address directly. The API rejects sign-in from any other origin with `csrf_validation_failed` (shown as "Form security token expired"); an IDE browser preview on another port needs its origin added at API start, e.g. `Security__AllowedBrowserOrigins__2=http://127.0.0.1:<preview-port>`.
2. Sign in as `operator@demo.athera.local` using the private credential retrieval command above.
3. Open `/workspaces`, then **Konsol Pengembangan / Development Console**.
4. Select NUSA or SMDR, inspect status, create a login with a locally chosen password, then use a second browser/profile to sign in with the receipt email.
5. Confirm pause/resume requires confirmation; verify the tester loses and regains access without grant deletion.

## Known limitations / non-goals

- Local development only; the capability is absent in Production/Testing and disappears when `DevConsole:Enabled` is false.
- The console manages only pinned synthetic NUSA/SMDR demo pairs represented in active operator memberships.
- Created users receive only non-sensitive base role templates. Further access changes belong to the ordinary entity-admin/approval flow.
- Demo subscriptions are enforced locally; no commercial subscription service, email delivery, production deployment, or Product Owner acceptance is claimed.


## Restart the same retained sandbox after reboot

Run from the repository root with the local PostgreSQL container running. Shell 1 uses the same local `ATHERA_PG_APP_PASSWORD` as bootstrap (or its disposable default). It needs no operator password or migrator connection:

```sh
ATHERA_LOCAL_APP_PW="${ATHERA_PG_APP_PASSWORD:-athera_dev_local_app_pw}"
runtime_connection="Host=127.0.0.1;Port=55433;Database=athera_e2e_20261127001235_71347;Username=athera_app;Password=\"${ATHERA_LOCAL_APP_PW//\"/\"\"}\""
env ASPNETCORE_ENVIRONMENT=Development \
  Urls=http://127.0.0.1:5200 \
  DevConsole__Enabled=true \
  Security__Passkeys__Origin=http://localhost:3200 \
  Security__DataProtection__CertificatePath="$HOME/.athera/dp/athera-dataprotection.pfx" \
  Security__DataProtection__CertificatePassword="$(cat "$HOME/.athera/dp/cert-password")" \
  Security__DataProtection__KeyRingPath="$HOME/.athera/dp/keyring" \
  ConnectionStrings__Runtime="$runtime_connection" \
  dotnet run --project src/Orphac.Athera.Api --no-build --no-launch-profile
```

Build before restart when the UI changed. Use the normal `.next` build for the primary installation, or the reviewed isolated directory when avoiding disruption:

```sh
NEXT_DIST_DIR=.next/devconsole-e2e npm --prefix apps/web run build
```

Shell 2 starts that web build:

```sh
env ATHERA_API_UPSTREAM=http://127.0.0.1:5200 NEXT_DIST_DIR=.next/devconsole-e2e npm --prefix apps/web run start
```

For a new disposable sandbox without browser tests, run `scripts/dev/e2e-fresh-db.sh --prepare-dev-console`; it prints only the allocated sandbox ID, loopback host/port, and a pointer to this guide, then exits before Playwright. It never prints a connection string or password.
