# S44 Owner UAT — a customer's purchase order becomes a draft Sales Order

Nothing here is an acceptance; the sign-off block is blank until the Owner fills it.

## Start
As in the [S43 script](../S43/UAT.md). With the scripted model the extraction is fixed to the sample document; with the real model (`qwen3.5:9b` through Ollama) the document is actually read and takes about a minute. Sample files: `services/assistant/tests/fixtures/customer-po-digital.pdf` and `customer-po-scanned.pdf`.

## Steps
| # | Do | Expect |
|---|---|---|
| 1 | Sign in as `dewi.lestari@demo.athera.local` (Sales Officer), open the Jakarta entity, go to Sales, open Ask Athera. | A paperclip beside the question box. |
| 2 | Attach `customer-po-digital.pdf` and send (no question needed). | The file name as your message, a short answer, and a blue-washed card "Draft sales order · GRN/PO/2026/1207 · 3 lines · 1 to check" with "Review draft" and "Dismiss". |
| 3 | Look at Sales orders: is there a new order? | No. Nothing has been created. |
| 4 | Click "Review draft". | The normal new-order form, filled in: customer Graha Ritel Nusantara, delivery date 19 December 2026, terms 30, reference GRN/PO/2026/1207, three lines with quantities 12, 40, 3 and prices 95000, 82500, 600000. Above it a notice naming the file, a link to open it, and what the document printed. The seal line carries an amber note: matched by description, confirm the item. No tax code is chosen. |
| 5 | Open the customer's document from the notice and compare. | The PDF opens in a new tab. |
| 6 | Change anything you like, choose tax codes if wanted, save the draft. | A draft Sales Order appears in the list with the customer's reference. In the panel the card now reads "Saved as …". |
| 7 | Open Documents for the entity. | The customer's PDF is listed, linked to the new sales order. |
| 8 | Attach the same file again, then click "Dismiss" on the new card. | The card reads "Dismissed"; no order is created. |
| 9 | Sign in as `rina.utami@demo.athera.local` (no sales rights), open Ask Athera. | No paperclip. |
| 10 | Optional, real model: attach `customer-po-scanned.pdf` (an image-only scan). | The same draft as in step 2, after about a minute. |

## Evidence the system keeps (optional check)
```sh
PGPASSWORD=athera_dev_local_migrator_pw psql -h 127.0.0.1 -p 55433 -U athera_migrator -d athera_dev -c \
 "select p.status, p.result_record_number, p.decided_at_utc, a.file_name, a.sha256_hash
    from assistant.proposals p join assistant.attachments a using (tenant_id, legal_entity_id, attachment_id)
   order by p.created_at_utc desc limit 5;"
```
Expect one `CONFIRMED` row with the order's number and one `DISMISSED` row, each with the file's hash.

## What to judge
A. Behaviour: is "attach, review in the normal form, save" the right way to confirm? Is anything prefilled that should not be, or missing that should be?
B. Ownership: the order is created by the sales module when you save, exactly as a hand-entered one.
C. Controls: steps 3, 8 and 9; one order per draft.
D. Evidence: [README](README.md) and its logs for `6487884`.

## Owner sign-off (Owner only)
- Reviewed SHA: `____________________`
- Outcome per pillar A / B / C / D: `____________________`
- Defects and exemptions: `____________________`
- Decision, name, date, signature: `____________________`
