# S31 — FIFO layered costing

Status: **IN PROGRESS**. Verification tier: **T1 Financial Critical**. Policy: **ATH-CR-017, OD-19 clarification**.

## Accounting rules

- Existing and new items default to perpetual moving average. FIFO is opt-in for stocked items before their first valued movement, across all legal entities that use the shared item. A zero on-hand balance does not reopen method selection.
- Cost is assigned at the existing legal entity, item, functional currency and valuation-group boundary. Physical location, quality status and lot eligibility are resolved by the existing stock controls. The FIFO order uses the receipt's posting sequence for a deterministic perpetual cost flow. No already-posted issue is repriced by a later entry. Any FIFO backdating that would place an earlier posting date behind a later valuation is blocked.
- Each receipt, opening balance, or positive adjustment creates a layer. A layer retains its original source identity. Each issue consumes oldest eligible carrying value in order and records the exact quantities and amounts used. A partial use rounds to four decimal places; the final use takes the full remaining carrying amount. Quantity uses six decimal places. Zero-cost bonus stock is a real layer requiring an auditable quantity issue without a fabricated journal amount.
- A return linked to an accepted receipt uses remaining cost from that source. When the source cannot support the requested quantity, require an explicit supported correction path. An internal transfer must preserve the original cost and provenance across both legs and keep in-transit value reconciled.
- For DEC-P2P-013, capitalize only the supported open quantity attributable to the matched receipt. A partial bill allocates remaining coverage proportionately across the receipt's outstanding billable quantity, with cumulative or final-line residual handling. Book the rest to the existing approved price-difference P&L account. Capitalization must not reduce any layer below zero. The ledger carries sufficient source evidence to reproduce the split, including stock temporarily in transit.
- General value-only adjustments require an auditable allocation basis and preserve nonnegative carrying values per layer. Use the same preview and posting calculation.

## Ownership and transaction

Catalog owns the method on the item and finance-sensitive change validation. Inventory owns layer balances as projections and immutable source-linked layer activity. Procurement, AP, fulfillment and inventory-operation coordinators remain the owners of their documents. Valuation layers and the existing position, pool, journal, and outbox changes participate in the caller's PostgreSQL transaction. Serialize by item method before pool mutation and by pool before consumption. Reject pool/layer divergence. Posted source replay returns the original result.

Tenant/entity-scoped foreign keys and forced RLS protect layers and their activity. Use the existing authorized Catalog update action and existing posting permissions per entity. The first valued movement freezes the method in PostgreSQL as well as in the application. The method is displayed in Catalog; financial outputs expose enough source detail to reconcile the inventory control account.

## Verification

Cover rounding and final residual, source-limited return, receipt price variance with unrelated stock on hand, transfer provenance, negative value/stock, post-lock method edits, concurrent consumption, replay, transaction rollback, hostile scope and migration round trip. Run the Stage 3 handover's S31 neighbor filter, web contract and build checks, and a focused Chromium flow. Keep Product Owner acceptance pending.

## Continuation

Implement and verify the cost-allocation calculation first. Wire layer persistence and posting adapters together before enabling FIFO selection. Complete S31 verification before starting S32.
