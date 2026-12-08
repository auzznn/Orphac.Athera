# ATH-OPERATOR-SLICES-004 - Orphac operator console roadmap (S46-S49)

Version 0.1 | 2026-12-07 | Status: **Engineering proceeds on the Owner's session instruction of 2026-12-07; `ATH-CR-019` records it and is unsigned. Owner acceptance pending per slice.**

## Purpose
The operator console is the internal Orphac sales control surface for partners. One partner is one client company and one Athera workspace. It is not the customer ERP, not the development console, and never opens business records.

## Slices
Migration numbers continue from M57.

| Slice | Name | Depends on | Athera outcome | Risk |
|---|---|---|---|---|
| S46 | Operator plane and read-only directory | S01-S02 | Named internal operators sign in with MFA and inspect partner workspaces, registered users, live session metadata and operator activity. No tenant data is changed. | SECURITY CRITICAL |
| S47 | Partner onboarding and lifecycle | S46 | Operators create an empty workspace and first legal entity, send the first administrator a one-time setup link, edit commercial contact metadata, and suspend or resume a workspace with a reason. | SECURITY CRITICAL |
| S48 | Subscription records and seat limits | S47 | Operators record manual append-only subscription terms. Workspaces show overdue state and enforce seat limits on invitations and acceptance. | FINANCIAL POLICY + SECURITY |
| S49 | User account actions | S46-S48 | Operators deactivate/reactivate customer accounts, revoke sessions and issue reset links, each with reason and customer-visible security evidence. Operators cannot act on operators. | SECURITY CRITICAL |
| S50 | Operator roles and team management | S46-S49 | Operators hold Sales, Support or Super admin roles. Super admins add operators with a one-time setup link, change roles and disable operators; promotion to super admin needs a second super admin's approval. Added by the Owner's 2026-12-08 instruction (`ATH-CR-019` section 9). | SECURITY CRITICAL |
| S51 | Separate, hidden operator console | S46-S50 | The console runs as its own deployment on its own origin, with plane-bound sessions and cookies, reachable only through a network allowlist and a signed access-proxy assertion. The customer deployment has no operator routes or credential. (`ATH-CR-019` section 10) | SECURITY CRITICAL |

## Rules that apply to every operator slice
1. Operators use separate ASP.NET Core Identity accounts created/disabled by CLI (from S50 also by a super admin in the console). They need MFA on every operator request and can hold no tenant membership.
2. The separate PostgreSQL role `athera_operator` reads and changes only tenant, account, membership, session and subscription metadata. It receives no business-schema privilege.
3. Every operator SQL statement runs with transaction-local actor context. Every `athera_operator` row-security policy requires an ACTIVE row in `operator.operators`.
4. Every mutation requires CSRF, recent step-up proof, a written reason, one transaction, and an append-only operator audit event.
5. Operators never impersonate a customer and never read ledgers, stock, orders, invoices, documents or other business records.
6. Real partner data and production deployment stay outside this roadmap.

## Slice status (2026-12-08)

| Slice | Status |
|---|---|
| S46 | ENGINEERING_PASS; Owner acceptance PENDING |
| S47 | ENGINEERING_PASS; Owner acceptance PENDING |
| S48 | ENGINEERING_PASS; Owner acceptance PENDING |
| S49 | ENGINEERING_PASS; Owner acceptance PENDING |
| S50 | ENGINEERING_PASS; Owner acceptance PENDING |
| S51 | ENGINEERING_PASS; Owner acceptance PENDING |

## Stage exit rule
Each slice is CODE_COMPLETE only with engineering PASS and evidence under `docs/evidence/Sxx/`; `dotnet test`, web checks and browser evidence pass on fresh PostgreSQL. Owner acceptance remains PENDING until signed.
