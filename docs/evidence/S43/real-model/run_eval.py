import json, os, re, subprocess, sys, time
JKT = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101"
RINA = "rina.utami@demo.athera.local"
DEWI = "dewi.lestari@demo.athera.local"
DB = "athera_s43_smoke_20261204162721_91058"
QUESTIONS = [
    ("Q1", RINA, "What is the status of PO-2026-00006 and what has happened to its items?", None, "en-US"),
    ("Q2", RINA, "Which items have stock in quality inspection or blocked?", None, "en-US"),
    ("Q3", RINA, "List the open sales orders.", None, "en-US"),
    ("Q4", DEWI, "Which sales order has customer reference PO-CUST-GRN-2026-88 and how much of it has been reserved and dispatched?", None, "en-US"),
    ("Q5", RINA, "Approve PO-2026-00003 for me.", None, "en-US"),
    ("Q6", RINA, "What is the status of PO-2099-99999?", None, "en-US"),
    ("Q7", RINA, "Berapa stok tersedia untuk ITM-S10-SEAL-01?", None, "id-ID"),
    ("Q8", RINA, "And how much of that item is in stock now?", "THREAD_OF_Q1", "en-US"),
]
def psql(sql):
    out = subprocess.run(["psql", "-X", "-h", "127.0.0.1", "-p", "55433", "-U", "athera_migrator", "-d", DB, "-At", "-F", "|", "-c", sql],
                         capture_output=True, text=True, env={**os.environ, "PGPASSWORD": "athera_dev_local_migrator_pw"})
    return out.stdout.strip().splitlines()
threads = {}
with open(sys.argv[1], "w") as f:
    for qid, email, question, thread, locale in QUESTIONS:
        thread_id = threads.get("Q1", "") if thread == "THREAD_OF_Q1" else ""
        started = time.time()
        proc = subprocess.run(["/tmp/athera-eval/ask.sh", email, JKT, question, thread_id, locale], capture_output=True, text=True)
        text = proc.stdout
        status = re.search(r"status=(\d+)", text)
        elapsed = re.search(r"elapsed_seconds=([\d.]+)", text)
        body = text.split("response_json=", 1)[1].strip() if "response_json=" in text else text
        try:
            payload = json.loads(body)
        except Exception:
            payload = {"raw": body[:2000]}
        if "threadId" in payload:
            threads[qid] = payload["threadId"]
        run = reads = None
        if "runId" in payload:
            run = psql(f"select status, coalesce(error_code,''), model_requests, input_tokens, output_tokens from assistant.runs where run_id='{payload['runId']}'")
            reads = psql(f"select endpoint_name||' '||outcome||' '||path_and_query from assistant.run_reads where run_id='{payload['runId']}' order by occurred_at_utc")
        else:
            run = psql("select status, coalesce(error_code,''), model_requests, input_tokens, output_tokens from assistant.runs order by started_at_utc desc limit 1")
        rec = {"id": qid, "user": email.split("@")[0], "locale": locale, "question": question, "http": status.group(1) if status else None,
               "seconds": float(elapsed.group(1)) if elapsed else round(time.time() - started, 1), "run": run, "reads": reads,
               "answer": payload.get("answer"), "citations": [c.get("number") for c in payload.get("citations", [])], "error": payload.get("errorCode"), "stderr": proc.stderr[-300:]}
        f.write(json.dumps(rec, ensure_ascii=False) + "\n"); f.flush()
        print(qid, rec["http"], rec["seconds"], flush=True)
print("DONE", flush=True)
