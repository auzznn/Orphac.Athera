# Stage 4 costing UAT

Use synthetic data in a dedicated workspace and an open financial period. Sign in with separate finance preparer and approver identities. Give each only the permissions needed for their action.

## FIFO and supplier billing

1. In Catalog, select FIFO on a new stocked item. Receive 100 units at IDR 50,000. Issue 60 and dispatch a transfer for 10.
2. Post a matched supplier bill for 100 at IDR 55,000 with independent approval. Check the IDR 500,000 price difference splits into IDR 150,000 for on-hand inventory, IDR 50,000 for in-transit inventory, and IDR 300,000 for issued stock.
3. Receive the transfer as a different user. Verify the receipt carries IDR 550,000 and preserves original layer provenance. Check the inventory ledger, journal and in-transit reconciliation.
4. Try to change the costing method. The catalog and service should reject the change.

## Standard cost and close

1. Select Standard cost on a new stocked item. Prepare an effective-dated standard of IDR 50,000 with a cost basis reference. Try to approve with the same user. In Finance, open Inventory Costing and verify a different approver can approve after re-authentication.
2. Accept 10 units at IDR 40,000. Verify inventory of IDR 500,000, actual receipt accrual of IDR 400,000, and a credit of IDR 100,000 to Purchase Price Variance.
3. Issue 2 units and dispatch 3 in a transfer. Approve a standard of IDR 55,000. Verify revaluation of IDR 25,000 on hand and IDR 15,000 in transit. Receive the transfer and verify IDR 165,000 moves back to inventory.
4. Open the period-close checklist. Inspect the source journals and variance amounts. Record a review after re-authentication. Post a subsequent variance and verify that the recorded review is pending again.

## Landed cost and correction

1. On a FIFO item, receive 10 units at IDR 50,000, issue 2 and transfer 3. Create and post a supported non-PO freight bill for IDR 100,000 using separate users.
2. In Inventory, prepare a landed cost allocation for that bill and receipt. Select a basis and enter the freight evidence reference. Confirm the preparer cannot post it.
3. Approve as the reviewer. Verify IDR 50,000 on hand, IDR 30,000 in transit, and IDR 20,000 in expense. Verify the journal balances. Retry approval and verify the same journal reference.
4. Receive the transfer. Verify its carrying value is IDR 180,000. Prepare and independently approve a linked correction. Verify the current pool returns to IDR 400,000 and the original voucher remains available.
