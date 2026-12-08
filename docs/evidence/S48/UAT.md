# S48 — Subscription records and seat limits: UAT script

Prerequisites: local dev sandbox running (scripts/dev/up.sh), an operator account signed in to /operator with MFA, and one partner workspace with one admin.

## Operator: record subscription terms
1. Open `/operator`, find the partner. The list shows Plan, Paid through and — when payment lapsed — a red-bordered "Jatuh tempo / Overdue" badge with a dot icon and text (not colour alone).
2. Filter the list by Langganan: Tanpa langganan / Uji coba / Aktif / Jatuh tempo / Dibatalkan. Only matching workspaces remain.
3. Open the partner detail. The Langganan/Subscription section shows: nothing recorded yet, or the current plan, status, billing cycle, price (formatted Rupiah), seat limit, start, paid-through, seats used vs limit, and a history table with the recording operator's name.
4. Click "Catat ketentuan baru / Record new terms". The form is prefilled from the current version. Set seat limit to exactly the number of active members. Write a reason. Submit.
5. First submission shows the step-up dialog; confirm your password, close it and submit again. "Ketentuan tercatat / Terms recorded." appears. The seat counter now reads e.g. 1 / 1.

## Customer: seat limit blocks invitations
6. Sign in as the customer admin. Open the workspace admin page. Next to the outbox counters a new counter reads "Kursi: 1 / 1" / "Seats: 1 / 1".
7. Try to invite a new person. After step-up, the page shows a plain-language message: the workspace already uses all its seats; remove a member, revoke a pending invitation, or ask Orphac to raise the limit. Nothing is created.
8. Inviting an email that already belongs to an active member still works — members do not consume extra seats.

## Operator: raise the limit
9. Back in the operator console, record new terms with a higher seat limit (e.g. 5). The counter becomes 1 / 5.
10. The customer admin retries the same invitation: it is created and the invitation link is shown.
11. Lowering the limit below usage never removes members — everyone keeps working; only new seats are blocked.

## Audit and immutability
12. The partner's audit log (customer-visible) shows "Orphac recorded subscription terms" with the plan name and seat count — and no price.
13. The operator activity log shows SUBSCRIPTION_RECORDED with full details including the reason.
