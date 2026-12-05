import json, sys, urllib.request, http.cookiejar
BASE="http://127.0.0.1:5210"; T="aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01"; E="aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101"
def session(email):
    jar=http.cookiejar.CookieJar(); op=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))
    def call(method, path, body=None, csrf=None):
        req=urllib.request.Request(BASE+path, method=method, data=json.dumps(body).encode() if body is not None else None, headers={"Origin":BASE,"content-type":"application/json", **({"X-CSRF-Token":csrf} if csrf else {})})
        try:
            with op.open(req, timeout=60) as r: return r.status, json.loads(r.read() or b"null")
        except urllib.error.HTTPError as e: return e.code, json.loads(e.read() or b"null")
    _, c = call("GET","/api/auth/csrf"); st, s = call("POST","/api/auth/login", {"email":email,"password":"AtheraDemo!2026","rememberMe":False}, c["requestToken"])
    return call, s["csrfToken"]
if __name__=="__main__":
    call,_=session("budi.santoso@demo.athera.local"); P=f"/api/workspaces/{T}/entities/{E}"
    _,d=call("GET",P+"/payables/overview"); print("PAYABLES open", d["openPayableTotalIdr"], "blocked", d["blockedPayableCount"], "pendingApprovalBills", d["pendingApprovalBillCount"], "| bills", [(b.get("billNumber") or b.get("supplierInvoiceNumber"), b.get("status")) for b in d["bills"]][:8])
    _,d=call("GET",P+"/finance/periods"); print("PERIODS", [(p.get("periodCode") or p.get("code"), p.get("status")) for p in d["items"]][:14])
    _,d=call("GET",P+"/receivables/overview"); print("AR aging", d["aging"]); print("AR open", [(r.get("receivableNumber"), r.get("invoiceNumber"), r.get("remainingOpenAmount") or r.get("openAmount")) for r in d["openReceivables"]][:8])
    _,d=call("GET",P+"/billing/overview"); print("INVOICES", [(i["invoiceNumber"], i["documentType"], i["status"], i["grandTotalAmount"]) for i in d["invoices"]][:8])
    _,d=call("GET",P+"/payments/overview"); print("BANK statements", [{k:v for k,v in s.items() if k in ("statementReference","status","isFinalized","closingBalance","unmatchedLineCount")} for s in d["bankStatements"]][:5], "| payments", [(p.get("paymentNumber"), p.get("status")) for p in d["payments"]][:6])
    _,d=call("GET",P+"/documents/overview"); print("DOCS", [(x["documentNumber"], x["fileName"], x["sourceDocumentType"], x["sourceDocumentNumber"]) for x in d["documents"]][:6])
    _,d=call("GET",P+"/finance/journals?pageSize=5"); print("JOURNALS total", d["totalCount"], [(j.get("journalNumber"), j.get("totalDebit"), j.get("description","")[:30]) for j in d["items"]])
    _,d=call("GET",P+"/sales-orders"); print("SO", [(o.get("soNumber") or o["draftCode"], o["status"]) for o in d["items"]])
    _,d=call("GET",P+"/procurement/purchase-orders"); print("PO open", [(o["poNumber"], o["remainingOpenBaseQuantity"]) for o in d["items"] if float(o["remainingOpenBaseQuantity"])>0])
    o=json.load(open("/Users/Shared/Workspace/orphac/Orphac.Athera/docs/contracts/openapi.v1.json"))["components"]["schemas"]["CreatePartnerRequest"]; print("CreatePartnerRequest", o.get("required"), list(o["properties"].keys()))
