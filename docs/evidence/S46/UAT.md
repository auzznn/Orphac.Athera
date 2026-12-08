# S46 Owner UAT — internal operator plane and read-only directory

Nothing here is acceptance; the sign-off block is blank until the Owner fills it. Use a local fresh database and never paste the operator password into chat, screenshots or the report.

## Prepare

1. Start PostgreSQL and the app through `scripts/dev/bootstrap-postgres.sh` and `scripts/dev/up.sh` (or the fresh-database E2E path).
2. Create a disposable operator with the migrator CLI. Since S47 the CLI creates a password-less account and prints a one-time setup link; open that link in the browser, choose a local-only test password, then sign in:

   ```bash
   dotnet run --project src/Orphac.Athera.Api --no-launch-profile -- \
     --create-operator sales.operator@demo.athera.local --name "Sales Operator"
   ```

3. Sign in as that operator. A zero-workspace operator should land on `/operator` and first be told to set up MFA.

| # | Do | Expect |
|---|---|---|
| 1 | Open `/profile`, complete password step-up, enrol an authenticator, then return to `/operator`. | The operator console opens. It is clearly marked “Orphac internal” and shows only Partners, Users and Activity. |
| 2 | Open Partners. Search for `NUSA`, change status filters, and use paging if enough rows exist. | Only tenant/workspace metadata appears: code, name, status, entity count, seats, sign-in and creation times. No business records. |
| 3 | Open the NUSA partner detail. | Legal entities, members, access summaries, MFA state, sign-in times and pending invitations are readable. No invitation token, password hash, security stamp, protected ticket or passkey state appears. |
| 4 | Open Users and then a member detail. | Account status, MFA, workspace count, memberships and live session metadata are readable. Session rows show time, IP and device only. |
| 5 | Open Activity. | Operator creation/disable administration appears newest first with the actor shown as command line where appropriate. |
| 6 | Sign in as an ordinary tenant administrator who is not an operator and open `/operator`. | Access is denied without exposing directory data. |
| 7 | Sign in as the operator in a fresh password-only session (before MFA completion) and open `/operator`. | The console refuses access and directs the account to the security profile for MFA. |
| 8 | On a phone-width viewport, repeat Partners. | The page itself does not slide sideways; wide tables scroll inside their own container. |
| 9 | Disable the operator with `--disable-operator sales.operator@demo.athera.local`, then refresh `/operator`. | Access is denied and existing live sessions are revoked. |

What to judge: whether the directory answers the sales-operator questions without exposing customer business records or authentication secrets; whether the internal marker and read-only posture are unmistakable; whether the copy is plain in Indonesian and English.

## Owner sign-off (Owner only)

- Reviewed SHA: `____________________`
- Outcome per pillar A / B / C / D: `____________________`
- Defects and exemptions: `____________________`
- Decision, name, date, signature: `____________________`
