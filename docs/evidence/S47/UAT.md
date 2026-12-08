# S47 Owner UAT — partner onboarding and lifecycle

Nothing here is acceptance; the sign-off block is blank until the Owner fills it. Use a local fresh database and never paste setup links or passwords into chat, screenshots or the report.

## Prepare

1. Start PostgreSQL and the app through `scripts/dev/bootstrap-postgres.sh` and `scripts/dev/up.sh` (the operator console is enabled there with `OperatorConsole:CustomerAppBaseUrl` pointing at the local web app).
2. Create a disposable operator; the CLI prints a one-time setup link:

   ```bash
   dotnet run --project src/Orphac.Athera.Api --no-launch-profile -- \
     --create-operator sales.operator@demo.athera.local --name "Sales Operator"
   ```

3. Open the printed link, choose a local-only password, sign in, and enrol an authenticator in `/profile` before opening `/operator`.

| # | Do | Expect |
|---|---|---|
| 1 | On `/operator`, choose “New partner” / “Mitra baru”. | A single form in five sections: workspace, first legal entity, commercial profile, first administrator, reason. |
| 2 | Submit with a missing or blank reason. | The change is refused; nothing is created. |
| 3 | Complete the form with a written reason and submit. | A receipt panel appears once with the setup link, a copy button and a plain warning that the link cannot be shown again and expires in 72 hours. |
| 4 | Open the link in a private window, set a password, then sign in as the new admin. | The admin sees exactly one workspace. Reopening the same link shows the invalid-link page. |
| 5 | Back as the operator, open the partner detail. | The commercial profile is visible; Suspend is offered; each entity without an active administrator offers “Add admin”. |
| 6 | Edit the profile, save with a reason. | The change persists and the version moves forward. |
| 7 | Suspend the workspace with a written reason. | The dialog explains members lose access immediately and keep their roles. As the admin, the next business navigation is blocked; another tenant is unaffected. |
| 8 | Resume the workspace with a written reason. | The admin’s access returns with the same grants. |
| 9 | Open Activity. | Partner creation, suspension, resumption and profile edits appear with operator, time, workspace and reason. |
| 10 | As a customer-side check, open the new workspace as the admin and inspect the entity’s own audit surface. | The operator’s provisioning action is visible to the customer (OD-33). |
| 11 | Try to create a second partner reusing the first admin’s email or the same workspace code. | Both are refused with plain explanations; nothing partial is left behind. |
| 12 | On a phone-width viewport, repeat the partner detail. | The page itself does not slide sideways; wide tables scroll inside their own container. |

What to judge: whether onboarding one partner is a single trustworthy motion; whether the one-time link handoff is hard to misuse; whether suspension communicates its impact honestly; whether the copy is plain in Indonesian and English.

## Owner sign-off (Owner only)

- Reviewed SHA: `____________________`
- Outcome per pillar A / B / C / D: `____________________`
- Defects and exemptions: `____________________`
- Decision, name, date, signature: `____________________`
