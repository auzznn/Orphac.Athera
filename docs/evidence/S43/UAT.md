# S43 Owner UAT — Ask Athera, questions answered from records

Nothing here is an acceptance; the sign-off block at the end is blank until the Owner fills it.

## Start
The assistant needs a model endpoint. Without a GPU, use the scripted model that ships with the service: it always lists purchase orders and reports the first one. It proves the path, not the quality of answers.

```sh
# terminal 1 - scripted model
cd services/assistant && uv run python -m devtools.fake_model --port 5320
# terminal 2 - database, API, assistant service, web
ATHERA_ASSISTANT_MODEL_BASE_URL=http://127.0.0.1:5320/v1 ATHERA_ASSISTANT_MODEL_NAME=fake-model scripts/dev/up.sh
```
Web: `http://127.0.0.1:3200`. Demo password: `AtheraDemo!2026`. To use the real model installed on this Mac instead (slow here: one to two and a half minutes per question):

```sh
OLLAMA_HOST=127.0.0.1:11434 ollama serve      # if it is not already running
ATHERA_ASSISTANT_MODEL_BASE_URL=http://127.0.0.1:11434/v1 ATHERA_ASSISTANT_MODEL_NAME=qwen3.5:9b scripts/dev/up.sh
```
Any other self-hosted OpenAI-compatible endpoint works the same way (loopback or a private address).

## Steps
| # | Do | Expect |
|---|---|---|
| 1 | Sign in as `rina.utami@demo.athera.local`, open PT Nusantara Distribusi Jakarta, go to Purchasing. | An "Ask Athera" button with the Athera mark in the top bar. |
| 2 | Open Ask Athera. | A panel on the right: a chip with the entity name, one sentence on what it answers, three example questions, a note that it only reads. The page behind stays usable on a wide screen. |
| 3 | Click an example. | The question is placed in the box and not sent. |
| 4 | Send "Which purchase orders are still open?". | A thin blue line while it works, then an answer and, under "Records used", a row with a purchase order number and supplier. |
| 5 | Click that row. | The purchase order opens on the Purchasing page. |
| 6 | With the order open, look at the panel. | A second chip names the order; the first example is about this order. |
| 7 | Reload the page and reopen the panel. | The earlier question and answer are still there. Use "New conversation" to clear them. |
| 8 | Sign out. Sign in as `siti.rahayu@demo.athera.local`. Open the Jakarta entity, then the Surabaya entity. | The button is present in Jakarta and absent in Surabaya. |
| 9 | Stop the scripted model (terminal 1), sign in as Rina, ask again. | A red notice: Ask Athera is not available, records are not affected, with "Ask again". Start the model again and "Ask again" answers. |
| 10 | Narrow the browser below 1440px and open the panel; then try a phone-sized window. | The panel becomes a sheet over a dimmed page; Escape closes it; on a phone it fills the screen. |

## Evidence the system keeps (optional check)
```sh
PGPASSWORD=athera_dev_local_migrator_pw psql -h 127.0.0.1 -p 55433 -U athera_migrator -d athera_dev -c \
 "select r.status, r.model_id, r.prompt_version, r.question, d.endpoint_name, d.outcome
    from assistant.runs r join assistant.run_reads d using (tenant_id, legal_entity_id, run_id)
   order by r.started_at_utc desc, d.occurred_at_utc limit 10;"
```
Expect one row per read the assistant made for each question, all `ALLOWED`, and no row for any write.

## What to judge
A. Behaviour: is the panel where you expect it, and is "answer plus the records used" the right shape?
B. Ownership: the assistant only reads; nothing in purchasing, stock or sales changed.
C. Controls: the Surabaya case in step 8; the evidence query above.
D. Evidence: [README](README.md) and its logs for `5929627`.

How good a real model's answers are is not part of this script. A first check is in [real-model/README.md](real-model/README.md); the fuller measurement is S45.

## Owner sign-off (Owner only)
- Reviewed SHA: `____________________`
- Outcome per pillar A / B / C / D: `____________________`
- Defects and exemptions: `____________________`
- Decision, name, date, signature: `____________________`
