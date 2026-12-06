"use client";

import { useEffect, useMemo, useState } from "react";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { openingApi, type ApiProblemError, type GlAccountDto } from "@/lib/api/client";
import type { components } from "@/lib/api/schema";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatIdr } from "@/lib/i18n/messages";

type Schema = components["schemas"];
type Line = Schema["OpeningRunLineInput"];
const fields = {
  accountId: ["Akun", "Account"], partnerId: ["Mitra", "Partner"], itemId: ["Barang", "Item"],
  warehouseId: ["Gudang", "Warehouse"], quantity: ["Jumlah satuan dasar", "Base quantity"],
  amount: ["Nilai (Rp)", "Amount (Rp)"], debitAmount: ["Debit (Rp)", "Debit (Rp)"],
  creditAmount: ["Kredit (Rp)", "Credit (Rp)"], externalReference: ["Referensi asli", "Original reference"],
  documentDate: ["Tanggal dokumen", "Document date"], dueDate: ["Jatuh tempo", "Due date"],
  description: ["Keterangan", "Description"], goodsReceiptLineId: ["Baris penerimaan", "Receipt line"], lotNumber: ["Lot", "Lot"],
} as const;
const areaFields: Record<string, (keyof Line)[]> = {
  GL: ["accountId", "debitAmount", "creditAmount", "description"],
  AR: ["partnerId", "externalReference", "documentDate", "dueDate", "amount"],
  AP: ["partnerId", "externalReference", "documentDate", "dueDate", "amount"],
  INVENTORY: ["itemId", "warehouseId", "lotNumber", "quantity", "amount"],
  GRNI: ["partnerId", "goodsReceiptLineId", "externalReference", "itemId", "warehouseId", "lotNumber", "quantity", "amount"],
};
const blank: Line = { accountId: null, partnerId: null, itemId: null, warehouseId: null, quantity: null, amount: null,
  debitAmount: null, creditAmount: null, externalReference: null, documentDate: null, dueDate: null, description: null };
const button = "min-h-10 rounded-sm border border-control bg-surface px-3 text-sm font-semibold hover:bg-hover disabled:opacity-50";
const input = "block min-h-10 w-full rounded-sm border border-control bg-surface px-2 text-sm text-ink";
const section = "space-y-4 rounded-md border border-hairline bg-surface p-4 sm:p-5";

export function OpeningBalances({ tenantId, entityId, actor, permissions, accounts }: {
  tenantId: string; entityId: string; actor: string; permissions: string[]; accounts: GlAccountDto[];
}) {
  const { locale } = useLocale();
  const id = locale === "id-ID";
  const tr = (indo: string, en: string) => id ? indo : en;
  const api = useMemo(() => openingApi(tenantId, entityId), [tenantId, entityId]);
  const [status, setStatus] = useState<Schema["OpeningStatus"]>();
  const [runs, setRuns] = useState<Schema["OpeningRun"][]>([]);
  const [area, setArea] = useState("GL");
  const [runId, setRunId] = useState("");
  const [detail, setDetail] = useState<Schema["OpeningRunDetail"]>();
  const [choices, setChoices] = useState<Schema["OpeningChoices"]>();
  const [lines, setLines] = useState<Line[]>([]);
  const [dirty, setDirty] = useState(false);
  const [matchNote, setMatchNote] = useState("");
  const [taxNote, setTaxNote] = useState("");
  const [note, setNote] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [revision, setRevision] = useState(0);
  const [confirm, setConfirm] = useState<{ title: string; message: string; confirmLabel?: string; action: () => Promise<unknown> }>();
  useEffect(() => {
    let current = true;
    Promise.all([api.status(), api.runs()]).then(([s, r]) => {
      if (current) { setStatus(s); setRuns(r); }
    }).catch(e => { if (current) setError(e.detail ?? e.message); });
    return () => { current = false; };
  }, [api, revision]);
  useEffect(() => {
    let current = true;
    if (runId) Promise.all([api.run(runId), api.choices(area)]).then(([d, c]) => {
      if (!current) return;
      setDetail(d); setChoices(c); setDirty(false);
      setLines(d.lines.length ? d.lines.map(l => ({ ...blank, ...Object.fromEntries(areaFields[area].map(k => [k, l[k] ?? null])) })) : [{ ...blank }]);
    }).catch(e => { if (current) setError(e.detail ?? e.message); });
    return () => { current = false; };
  }, [api, runId, area, revision]);
  async function act(fn: () => Promise<unknown>) {
    setBusy(true); setError(""); setConfirm(undefined);
    try { await fn(); setRevision(r => r + 1); setNote(""); }
    catch (e) { setError((e as ApiProblemError).detail ?? (e as Error).message); }
    finally { setBusy(false); }
  }
  const run = detail?.run.runId === runId ? detail?.run : undefined;
  const cutover = status?.operationalStatus === "CUTOVER";
  const prepare = permissions.includes("finance.opening.prepare");
  const approve = permissions.includes("finance.opening.approve");
  const editable = cutover && prepare && run?.status === "DRAFT" && run.createdByUserId === actor;
  const review = cutover && approve && run?.status === "SUBMITTED" && run.createdByUserId !== actor && run.submittedByUserId !== actor;
  const options: Partial<Record<keyof Line, Schema["OpeningChoice"][]>> = {
    accountId: accounts.filter(a => !a.isControlAccount && a.allowPosting && a.status === "ACTIVE").map(a => ({ id: a.accountId, label: a.accountCode + " · " + a.name })),
    partnerId: choices?.partners, itemId: choices?.items, warehouseId: choices?.warehouses, goodsReceiptLineId: choices?.receipts,
  };
  const select = (a: string, r = "") => { setArea(a); setRunId(r); setDetail(undefined); setDirty(false); setNote(""); setError(""); };
  const canLeave = () => !dirty || window.confirm(tr("Buang perubahan yang belum disimpan?", "Discard unsaved changes?"));
  const gate = status?.gate;
  return <div id="panel-opening" role="tabpanel" aria-labelledby="tab-btn-opening" className="space-y-5">
    {error && <p role="alert" className="text-sm text-danger">{error}</p>}
    {!status ? <p role="status">{tr("Memuat saldo awal…", "Loading opening balances…")}</p> : <>
      <section className={section}>
        <h2 className="text-lg font-semibold">{tr("Dokumen saldo awal", "Opening documents")} · {status.operationalStatus}</h2>
        <div className="flex flex-wrap gap-2">{Object.keys(areaFields).map(a =>
          <button key={a} className={button} aria-pressed={area === a} disabled={busy} onClick={() => { if (canLeave()) select(a); }}>
            {a} ({runs.filter(r => r.area === a).length})</button>)}</div>
        {(area === "INVENTORY" || area === "GRNI") && <p>{tr("Catat stok yang diterima dan belum ditagih hanya di diterima, belum ditagih.","Enter received, unbilled stock only in received, not yet billed.")}</p>}
        <div className="flex flex-wrap items-end gap-3"><div className="space-y-1"><label htmlFor="opening-run-select" className="block text-sm">{tr("Dokumen", "Run")}</label>
          <select id="opening-run-select" className={input} value={runId} disabled={busy} onChange={e => { if (canLeave()) select(area, e.target.value); }}>
            <option value="">{tr("Pilih dokumen", "Select run")}</option>{runs.filter(r => r.area === area).map(r =>
              <option key={r.runId} value={r.runId}>{r.notes || r.runId?.slice(0, 8)} · {r.status}</option>)}</select></div>
          {prepare && cutover && <button className={button} disabled={busy} onClick={() => {
            if (canLeave()) void act(async () => select(area, (await api.create(area)).runId));
          }}>{tr("Buat dokumen", "Create run")}</button>}</div>
        {run && <>
          {run.decisionNote && <p>{tr("Catatan keputusan", "Decision note")} · {run.decisionNote}</p>}
          {lines.map((line, index) => <fieldset disabled={!editable || busy} key={index} className="grid gap-3 border-t border-hairline pt-2 sm:grid-cols-3">
            <legend className="font-semibold">{tr("Baris", "Line")} {index + 1}</legend>
            {areaFields[area].map(k => {
              const fieldId = `opening-line-${index}-${k}`;
              const change = (value: string) => { setDirty(true); setLines(rows => rows.map((r, i) => i === index ? { ...r, [k]: value || null } : r)); };
              return <div key={k} className="space-y-1"><label htmlFor={fieldId} className="block text-sm">{fields[k][id ? 0 : 1]}</label>
                {k in options ? <select id={fieldId} className={input} value={line[k] ?? ""} onChange={e => change(e.target.value)}>
                  <option value="">—</option>{line[k] && !options[k]?.some(o => o.id === line[k]) && <option value={line[k]!}>{line[k]}</option>}
                  {options[k]?.map(o => <option value={o.id} key={o.id}>{o.label}</option>)}</select> :
                  <input id={fieldId} className={input} type={k.endsWith("Date") ? "date" : "text"} inputMode={["quantity","amount","debitAmount","creditAmount"].includes(k) ? "decimal" : undefined}
                    value={line[k] ?? ""} onChange={e => change(e.target.value)} />}</div>;
            })}
            {editable && lines.length > 1 && <button className={button} onClick={() => { setDirty(true); setLines(rows => rows.filter((_, i) => i !== index)); }}>{tr("Hapus baris", "Remove line")}</button>}
          </fieldset>)}
          <div className="flex flex-wrap gap-2">{editable && <>
            <button className={button} disabled={busy} onClick={() => { setDirty(true); setLines(rows => [...rows, { ...blank }]); }}>{tr("Tambah baris", "Add line")}</button>
            <button className={button} disabled={busy || !dirty} onClick={() => act(() => api.save(runId, lines))}>{tr("Simpan baris", "Save lines")}</button>
            <button className={button} disabled={busy || dirty || !detail?.lines.length} onClick={() => act(() => api.transition(runId, "submit"))}>{tr("Ajukan", "Submit")}</button></>}
            {cutover && prepare && run.status === "REJECTED" && run.createdByUserId === actor && <button className={button} disabled={busy} onClick={() => act(() => api.transition(runId, "redraft"))}>{tr("Revisi", "Revise")}</button>}
            {review && <><button className={button} disabled={busy} onClick={() => setConfirm({ title: tr("Setujui dan posting", "Approve and post"), message: tr("Semua baris akan diposting ke buku besar.", "All lines will post to the ledger."), action: () => api.transition(runId, "approve") })}>{tr("Setujui dan posting", "Approve and post")}</button>
              <label>{tr("Alasan penolakan", "Rejection reason")}<input className={input} maxLength={500} value={note} onChange={e => setNote(e.target.value)} /></label>
              <button className={button} disabled={busy || !note.trim()} onClick={() => act(() => api.reject(runId, note))}>{tr("Tolak", "Reject")}</button></>}</div>
        </>}
      </section>
      {gate && <section className={section}><h2 className="text-lg font-semibold">{tr("Rekonsiliasi kontrol", "Control reconciliations")}</h2>
        <div className="overflow-x-auto"><table className="w-full text-sm tabular-nums"><thead><tr>{[tr("Akun", "Account"), "GL", tr("Buku pembantu", "Subledger"), tr("Selisih", "Difference"), "Status"].map((h,i) => <th key={h} className={i ? "p-2 text-right" : "p-2 text-left"}>{h}</th>)}</tr></thead>
          <tbody>{gate.reconciliations.map(r => <tr key={r.purposeCode} className="border-t border-hairline"><td className="p-2">{r.accountCode} · {r.accountName || r.controlLabel}</td>
            {[r.glBalance,r.subledgerBalance,r.varianceAmount].map((v,i) => <td key={i} className="p-2 text-right">{formatIdr(v)}</td>)}<td className="p-2 text-right">{r.status}</td></tr>)}</tbody></table></div>
        <p>3300 · {tr("Ekuitas saldo awal", "Opening balance equity")} <strong>{formatIdr(gate.equityResidual)}</strong></p></section>}
      {cutover && <section className={section}><h2 className="text-lg font-semibold">{tr("Kesiapan operasional", "Go-live readiness")}</h2>
        {permissions.includes("finance.tax.manage") && status.taxCodes.some(c => !c.attested) && <label>{tr("Referensi tinjauan pajak", "Tax review evidence")}<input className={input} maxLength={500} value={taxNote} onChange={e => setTaxNote(e.target.value)} /></label>}
        {status.taxCodes.map(c => <div key={c.taxCodeId} className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline py-2">
          <span>{c.code} · {c.attested ? tr("Diattestasi", "Attested") : tr("Menunggu atestasi", "Awaiting attestation")}</span>
          {!c.attested && permissions.includes("finance.tax.manage") && <button className={button} disabled={busy || !taxNote.trim()} onClick={() =>
            setConfirm({ title: tr("Atestasi pajak", "Attest tax review"), confirmLabel: tr("Atestasi", "Attest"), message: c.code + " · " + taxNote, action: async () => { await api.attest(c.taxCodeId, taxNote); setTaxNote(""); } })}>{tr("Atestasi", "Attest")}</button>}</div>)}
        {gate && !gate.matchPolicyReviewed && permissions.includes("ap.approve") && <div className="flex flex-wrap items-end gap-2">
          <label>{tr("Bukti tinjauan kebijakan pencocokan", "Match policy review evidence")}<input className={input} value={matchNote} maxLength={500} onChange={e => setMatchNote(e.target.value)} /></label>
          <button className={button} disabled={busy || !matchNote.trim()} onClick={() => setConfirm({ title: tr("Setujui pencocokan tepat", "Review exact match"),
            message: tr("Konfirmasi pencocokan tiga arah dengan toleransi otomatis nol.", "Confirm three-way matching with zero automatic tolerance."),
            action: () => api.reviewMatch(matchNote) })}>{tr("Setujui pencocokan tepat", "Review exact match")}</button></div>}
        <ul className="list-disc pl-5">{gate?.blockingReasons.map(r => <li key={r}>{r}</li>)}</ul>
        {approve && <button className={button} disabled={busy || !gate?.canGoLive} onClick={() => setConfirm({ title: tr("Aktifkan operasi", "Go live"),
          message: tr("Posting operasional akan dibuka. Saldo awal tidak dapat diubah lagi.", "Operational posting will open. Opening balances will be locked."), action: api.goLive })}>{tr("Aktifkan operasi", "Go live")}</button>}
      </section>}
    </>}
    <ConfirmDialog open={!!confirm} title={confirm?.title ?? ""} description={confirm?.message ?? ""} confirmLabel={confirm?.confirmLabel ?? confirm?.title ?? ""}
      onCancel={() => setConfirm(undefined)} onConfirm={() => { if (confirm) void act(confirm.action); }} />
  </div>;
}
