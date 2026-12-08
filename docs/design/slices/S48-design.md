# S48 — Subscription records and seat limit

**Status: CODE_COMPLETE pending verification.** Slice plan: `docs/product/ATH-OPERATOR-SLICES-004.md`; operator plane ADR: `docs/architecture/ATH-ADR-OPERATOR-001.md`; depends on S46/S47.

## Module ownership and business flow

Orphac sells Athera workspaces manually: the sales operator records the agreed subscription terms as evidence. The record is **append-only operator metadata** — it never produces an invoice, tax or ledger effect (invariant: subscription records are metadata, not financial automation). The current terms decide two operational facts:

1. **Overdue state** — an ACTIVE term whose `paid_through` date is before today in Asia/Jakarta (the customer's legal timezone) is shown as overdue in the console. No access is blocked in S48; it is information for the operator.
2. **Seat limit** — the latest term's `seat_limit` is copied onto `platform.tenants.seat_limit` (NULL = unlimited) and enforced inside the tenant plane wherever a new seat is consumed: creating an invitation, accepting an invitation that creates a new membership, and dev-console test-user creation.

## Schema (M59_SubscriptionTerms)

- `operator.subscription_terms` — append-only (UPDATE/DELETE denied by trigger, same pattern as `operator.audit_events`): `term_id` PK, `tenant_id` FK, `version` int with `UNIQUE (tenant_id, version)` and `version >= 1`, `plan_name` (1–80), `status` CHECK IN (`TRIAL`, `ACTIVE`, `CANCELLED`), `billing_cycle` (`MONTHLY`, `ANNUAL`), `price_amount numeric(18,2) >= 0`, `currency_code char(3)` uppercase default `IDR`, `seat_limit int NULL >= 1`, `starts_on date`, `paid_through date NULL >= starts_on`, `notes text NULL ≤ 2000`, `reason` (1–500), `recorded_by_user_id`, `recorded_at_utc`. FORCE RLS; `athera_operator` SELECT+INSERT behind `operator.current_operator_is_active()`; nothing for `athera_app`.
- `platform.tenants.seat_limit int NULL CHECK (seat_limit IS NULL OR seat_limit >= 1)` — NULL means unlimited; all existing tenants stay NULL. `athera_operator` gains `UPDATE (seat_limit)`; `athera_app` already reads tenants. The EF `Tenant` entity gains the property (read/write through EF in the runtime plane is not used for writes — the operator plane writes it by SQL).

## Endpoints

### `POST /api/operator/partners/{tenantId}/subscription` (operator plane)

Body: `planName, status, billingCycle, priceAmount, currencyCode?, seatLimit?, startsOn, paidThrough?, notes?, expectedCurrentVersion, reason`. One operator transaction: read max version; mismatch with `expectedCurrentVersion` (0 = none yet) → 409 `concurrency_conflict`; insert version+1 (the unique index backs this under races — 23505 on `uq_subscription_terms_tenant_version` maps to the same 409); copy `seat_limit` onto `platform.tenants`; operator audit `SUBSCRIPTION_RECORDED` with the full payload; tenant audit row on the lowest-code entity whose summary names the plan and seat limit but **never the price** (price is commercially sensitive inside the customer workspace). Same gate as S47 mutations: operator + MFA + CSRF + step-up + reason. `priceAmount` must be a decimal with at most 2 decimal places else 400 `validation_failed`; `paidThrough` must not precede `startsOn`.

### Read side

- Partner list item and detail gain `subscription` (null when none recorded): `{version, planName, status, billingCycle, priceAmount, currencyCode, seatLimit, startsOn, paidThrough, overdue}`. `overdue` = status ACTIVE and `paid_through` < today's date in **Asia/Jakarta**, derived from the injected `TimeProvider` so tests can pin a moment when UTC and Jakarta dates differ.
- List gains filter `subscription=none|trial|active|overdue|cancelled` (case-insensitive).
- Detail gains `subscriptionHistory` (all versions newest first, with the recording operator's display name), `seatsUsed` (occupancy, below), `seatLimit` (current tenant value) and `pendingInvitationSeats`.
- `GET …/admin/overview` (tenant plane) gains `seatLimit` and `seatsUsed` occupancy.

## Seat occupancy (shared helper)

`SeatOccupancy` in `Orphac.Athera.Modules.Identity`:

- **Occupancy** = count of ACTIVE memberships in the tenant **plus** PENDING, unexpired invitations whose email does not already belong to an ACTIVE member of that tenant (an invitation for an existing member consumes no extra seat).
- **CreateInvitation** (`admin/invitations`): inside the entity scope, take `pg_advisory_xact_lock` on a tenant-seat key (`hashtextextended('seats:' || tenant_id, 0)`); when `seat_limit` is set and occupancy >= seat_limit → 409 `seat_limit_reached`. Inviting an email that is already an ACTIVE member of the tenant consumes no seat and is never blocked.
- **AcceptInvitation**: when acceptance will create a NEW membership (none exists yet), take the same lock and refuse 409 `seat_limit_reached` when ACTIVE memberships >= seat_limit — pending invitations are not counted here because this one is being redeemed. An existing active membership (second entity) is never blocked.
- **Dev-console test-user creation**: same rule as accept (a new membership is always created there).
- **Operator add-admin (S47) is exempt**: it is the bootstrap/recovery path under OD-31 — blocking the recovery path because of a commercial limit would lock the customer out of their own administration. Recorded here and in the ADR; CR-019 is not edited.
- Lowering a limit below current usage removes nobody; it blocks new seats only. The console detail shows the overage.

## Web

- **Operator console**: partner list gains plan / paid-through columns, an Overdue badge (text, not colour-only) and the subscription filter. Partner detail gains a Subscription section: current terms, a "Record new terms" form prefilled from current values with `expectedCurrentVersion`, step-up through the existing dialog, required reason, history table, seats X of Y with overage highlighted. Money formatted with the existing `formatIdr`/Intl decimal formatting — no floats in logic.
- **Customer admin page** (`(shell)/w/[tenantId]/[entityId]/admin`): shows "Seats: X of Y" (nothing when unlimited) and a plain-language EN+ID message on `seat_limit_reached`.

## Permission rules

Unchanged: operators never touch business data; subscription rows are operator-plane metadata with no customer-facing write. Customers see only the tenant audit summary (plan name, seat limit) — never the price.

## Tests

`S48SubscriptionPostgresTests.cs` (real PostgreSQL, real roles): record v1/v2, stale-version 409, parallel same-version race (one 201, one 409), append-only trigger denies UPDATE/DELETE even for athera_operator, `tenants.seat_limit` follows the latest term, Jakarta-midnight overdue boundary with a fake `TimeProvider`, subscription filter, tenant audit visible without price, denial matrix with no side effects, M59 down/up/up, updated privilege sweep. Seat enforcement matrix as listed in the slice brief: invite blocked at the limit, existing-member invite allowed, accept blocked when full, two parallel accepts for one seat → exactly one membership, second-entity accept allowed when full, dev-console creation blocked, NULL unlimited, lowering below usage keeps members but blocks new invites, operator add-admin exempt. S02 invitation tests rerun unchanged under NULL limits. Vitest + Playwright per brief.

## Owner-only decisions

None new: subscription terms are metadata recording by internal staff; no pricing, invoicing or tax automation is introduced.
