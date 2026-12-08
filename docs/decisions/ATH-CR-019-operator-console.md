# ATH-CR-019 - Scope and Architecture Change Request: Orphac operator console (S46-S49)

- **Affected documents:** `AGENTS.md` (authority line, invariants 1 and 2, new invariant 14), `PRODUCT.md` (new internal user), `docs/architecture/ATH-POSTGRES-SECURITY-001.md` (control-plane paragraph), `docs/architecture/ATH-DOMAIN-BOUNDARIES-001.md` (new Operator owner), `docs/decisions/ATH-CR-001-OD02-four-eyes-and-role-matrix.md` (first-admin bootstrap)
- **Proposed roadmap:** `docs/product/ATH-OPERATOR-SLICES-004.md`
- **Architecture record:** `docs/architecture/ATH-ADR-OPERATOR-001.md`
- **Raised by:** Engineering, on the Owner's instruction in the session of 2026-12-07
- **Status:** **OWNER INSTRUCTION RECORDED 2026-12-07; engineering proceeds on it. Not signed. The signature block below is blank.**

---

## 1. Question
The Owner instructed, in the session of 2026-12-07, that Athera gets an internal console for the Orphac sales team to manage partners. A partner is one client company with one Athera workspace. The console shows each partner's subscription, workspace and registered users, and lets staff create a workspace, suspend and resume it, record the subscription by hand and manage user accounts. The plan for S46-S49 was approved in the same session.

This adds scope outside S00-S45, adds the product's first cross-tenant read path (an exception to invariant 1 for directory, account and subscription metadata), adds a database role and a domain owner, and changes customer-facing invitation behaviour (seat limit). Under `ATH-PO-GOVERNANCE-001` each is an Owner decision, so it is recorded here for signature.

## 2. What changes
- **Scope:** S46-S49. See the roadmap.
- **Architecture:** one new PostgreSQL login role, `athera_operator`, with its own connection string and a fixed list of grants. It can read and write tenant, legal-entity, account, membership and session **metadata** across tenants and nothing in any business schema. The runtime role `athera_app` gains no cross-tenant access. Same binary; routes exist only when `OperatorConsole:Enabled=true`.
- **Domain map:** a new Operator module owns operators, the operator audit log, partner commercial profiles and subscription terms. It owns no business source document.
- **Identity:** operators are ASP.NET Core Identity accounts created only by command line, with MFA required on every request and no tenant membership.
- **Customer behaviour:** a workspace with a seat limit cannot invite or admit members past it.
- **Rule added to `AGENTS.md`:** invariant 14 (section 3, line 1 below).

## 3. Rulings the Owner gave in the session, and their limits
| # | Ruling | Limit that stays in force |
|---|---|---|
| 1 | A real operator console for internal Orphac staff, separate from the development console. | Operators never open business records (ledgers, stock, documents, invoices) and cannot sign in as a customer. Enforced by database grants, not by the UI. |
| 2 | Operators are separate accounts. | Created and disabled only by command line. MFA on every request. An operator cannot hold a tenant membership. |
| 3 | Billing is a manual subscription record. | No payment provider, no invoice, no tax, no ledger posting. Terms are append-only versions. |
| 4 | Overdue is a flag only. | No automatic lockout. A person suspends, with a written reason. |
| 5 | The seat limit is enforced. | Lowering a limit removes nobody; it only blocks new invitations and acceptances. |
| 6 | A new workspace's first admin gets a one-time setup link. | Link hashed at rest, single use, expiring, revocable, shown once. The person sets their own password; staff never know it. |

## 4. Decisions still open (default applies until the Owner rules)
| ID | Decision | Default until ruled |
|---|---|---|
| OD-31 | Whether an operator may grant `ENTITY_ADMIN` without the four-eyes approval case of ATH-CR-001 | Yes, only while the entity has no active admin (onboarding and recovery). Otherwise the customer's own approval flow applies. |
| OD-32 | Whether operators may ever view business records or impersonate | No. |
| OD-33 | Whether customers see operator actions in their own audit trail | Yes. Each operator action on a workspace also writes a tenant audit event. |
| OD-34 | Retention of the operator audit log and subscription history | Kept without deletion. |
| OD-35 | Who may be an operator | Named individuals. Superseded in part by the 2026-12-08 ruling (section 9): three roles, super admins may add operators from the console, the command line stays as break-glass. |
| OD-36 | Which role may suspend/resume a workspace and add a recovery entity admin | Suspend/resume: Sales and Super admin. Recovery admin: Support and Super admin. |
| OD-37 | Whether suspend/resume or operator disable also needs a second person | No; each is logged with a reason and reversible. |
| OD-38 | Whether operators must use a passkey (phishing-resistant sign-in) | Not in S51; arrives with Google Workspace through the access proxy's sign-in policy. |
| OD-39 | Access proxy and hosting for the operator console | Undecided; Cloudflare Tunnel + Access recommended as host-agnostic. |

## 5. Options
- **Option A - Authorize S46-S49 as planned** for design, code, local tests and local commits, with the limits in section 3 and the defaults in section 4.
- **Option B - Authorize S46-S47 only** (directory and onboarding); decide on subscriptions and seat enforcement later.
- **Option C - Decline;** workspaces stay seed-only.
- **Engineering recommendation:** Option A.

## 6. Risks the Owner should weigh
- **First cross-tenant path.** A compromised operator account or operator database credential exposes every partner's directory and account metadata, and can suspend workspaces. It cannot read business records. Mitigations: MFA on every request, step-up and a reason on every change, append-only audit, a separate role, and a recommended separate internal deployment.
- **Same process, two credentials.** If the console runs inside the public API process, a process compromise exposes the operator credential too. The ADR recommends a separate internal instance.
- **New anonymous page.** The account-setup endpoint is reachable without signing in. Tokens are hashed, short-lived and rate-limited.
- **A new workspace is empty.** Chart of accounts, periods, account mappings and tax codes are not provisioned, and no tax data is invented (invariant 11). Gaps found are recorded, not seeded around.
- **Real partner data stays blocked** until production deployment is authorized separately. Nothing here deploys anything.

## 7. Behavior until signed
Engineering proceeds with S46-S49 on the session instruction, as it did for `ATH-CR-016` and `ATH-CR-018`. If the Owner declines or narrows the scope, the console is switched off by leaving `OperatorConsole:Enabled` unset; seat limits stay NULL (unlimited) and no customer behaviour changes.

## 8. Product Owner Sign-Off (Owner Only)
- **Reviewer Name / Role:** `____________________`
- **Approved Option (`A` / `B` / `C` / custom):** `____________________`
- **Rulings on OD-31..OD-35:** `____________________`
- **Date:** `____________________`
- **Signature & Binding Conditions:** `____________________`

## 9. Addendum - Owner instruction of 2026-12-08 (S50, unsigned)
In the session of 2026-12-08 the Owner agreed to:

1. Operator roles: Sales, Support, Super admin.
2. A super admin may add operators from the console. Each new operator gets a new dedicated account, a one-time setup link and must enrol MFA before any access; existing accounts are never converted.
3. Only promotion to super admin (including re-enabling a disabled super admin) needs approval by a second super admin who is neither the requester nor the target. Adding Sales or Support operators needs no second person.
4. Nobody may change their own role, disable themselves or approve their own request, and the last active super admin cannot be demoted or disabled.
5. The command line remains the break-glass path for creating and disabling operators, including super admins.
6. Super admins gain no business-record access and cannot impersonate (OD-32 unchanged).
7. The Owner accepted the OD-36 and OD-37 defaults in the same session (instruction, not a signature).

Design: `docs/design/slices/S50-design.md`. Roadmap row S50 added to `docs/product/ATH-OPERATOR-SLICES-004.md`. The signature block in section 8 covers this addendum when signed.

## 10. Addendum - Owner instruction of 2026-12-08 (S51, unsigned)
The Owner chose to follow industry practice and hide the operator console from the internet. Google Workspace will be adopted later; hosting (VPS or AWS/Google Cloud) is undecided.

1. The console becomes a separate deployment (own web origin, own API instance, own cookies, plane-bound sessions) of the same codebase.
2. The customer deployment never maps operator routes and never holds the operator database credential.
3. Operators sign in only on the console; customers only on the customer app.
4. The console refuses any request that did not come through the configured network and, outside development, through a signed access-proxy assertion whose email matches the operator.
5. No provider account, DNS, tunnel or paid service is created by engineering; deployment remains an Owner action.

Design: `docs/design/slices/S51-design.md`.
