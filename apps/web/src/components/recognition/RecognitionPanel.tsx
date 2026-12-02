"use client";

import { useEffect, useMemo, useState } from "react";
import { recognitionApi, type ApiProblemError, type RecognitionInputDto, type RecognitionPeriodPreviewDto,
  type RecognitionRegisterDto, type RecognitionSourceDto } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const card = "rounded-md border border-hairline bg-surface p-4";
const field = "mt-1 min-h-10 w-full min-w-0 rounded-sm border border-control bg-surface px-3 text-sm text-ink";
const button = "min-h-10 rounded-sm border border-control bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50";
const primary = "min-h-10 rounded-sm bg-ink px-3 text-xs font-semibold text-canvas hover:bg-inkline disabled:opacity-50";

type Period = { periodId: string; periodCode: string; periodNumber: number | string; status: string };
type Form = { id: string; mode: "schedule" | "period" } | { id: string; mode: "reverse"; target: RecognitionRegisterDto };
type Decision = { row: RecognitionRegisterDto; approve: boolean };

export function RecognitionPanel({ tenantId, entityId, actor, permissions, currency, periods }: {
  tenantId: string; entityId: string; actor: string; permissions: string[]; currency: string; periods: Period[];
}) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => locale === "id-ID" ? id : en;
  const money = (amount: number | string) => new Intl.NumberFormat(locale, {
    style: "currency", currency, minimumFractionDigits: 0, maximumFractionDigits: 4,
  }).format(Number(amount));
  const canPrepare = permissions.includes("finance.journal.post");
  const canApprove = permissions.includes("finance.journal.approve");
  const api = useMemo(() => recognitionApi(tenantId, entityId), [tenantId, entityId]);
  const [requests, setRequests] = useState<RecognitionRegisterDto[] | null>(null);
  const [sources, setSources] = useState<RecognitionSourceDto[]>([]);
  const [sourceQuery, setSourceQuery] = useState("");
  const [periodId, setPeriodId] = useState("");
  const [preview, setPreview] = useState<RecognitionPeriodPreviewDto | null>(null);
  const [form, setForm] = useState<Form | null>(null);
  const [decision, setDecision] = useState<Decision | null>(null);
  const [revision, setRevision] = useState(0);
  const [problem, setProblem] = useState("");
  const [notice, setNotice] = useState("");
  const [busy, setBusy] = useState(false);
  const mode = form?.mode;
  const detail = (error: unknown) => (error as ApiProblemError).detail ?? (error as Error).message;

  useEffect(() => {
    let live = true;
    api.list().then((rows) => { if (live) setRequests(rows); })
      .catch((error) => { if (live) setProblem(detail(error)); });
    return () => { live = false; };
  }, [api, revision]);

  useEffect(() => {
    if (mode !== "schedule" || !canPrepare) return;
    let live = true;
    api.sources(sourceQuery).then((rows) => { if (live) setSources(rows); })
      .catch((error) => { if (live) setProblem(detail(error)); });
    return () => { live = false; };
  }, [api, canPrepare, mode, sourceQuery, revision]);

  async function submit(action: () => Promise<void>, message: string) {
    setBusy(true);
    setProblem("");
    setNotice("");
    try {
      await action();
      setNotice(message);
      setRevision((value) => value + 1);
    } catch (error) {
      setProblem(detail(error));
    } finally {
      setBusy(false);
    }
  }

  function start(mode: "schedule" | "period") {
    setProblem("");
    setPreview(null);
    setForm({ id: crypto.randomUUID(), mode });
  }

  function name(kind: string) {
    switch (kind) {
      case "DEFERRED_REVENUE": return tr("Pendapatan diterima di muka", "Deferred revenue");
      case "PREPAID_EXPENSE": return tr("Beban dibayar di muka", "Prepaid expense");
      case "PERIOD_RUN": return tr("Pengakuan akhir periode", "Period-end recognition");
      case "REVERSAL": return tr("Pembalikan", "Reversal");
      default: return kind;
    }
  }

  function status(value: string) {
    switch (value) {
      case "DRAFT": return tr("Menunggu persetujuan", "Awaiting approval");
      case "POSTED": return tr("Dibukukan", "Posted");
      case "CANCELLED": return tr("Dibatalkan", "Cancelled");
      case "REVERSED": return tr("Dibalik", "Reversed");
      default: return value;
    }
  }

  return <div className="space-y-4">
    <section className={card} aria-labelledby="recognition-heading">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <h2 className="text-lg font-semibold" id="recognition-heading">
          {tr("Pengakuan pendapatan dan beban", "Revenue and expense recognition")}
        </h2>
        {canPrepare && <div className="flex flex-wrap gap-2">
          <button className={primary} type="button" disabled={busy} onClick={() => start("period")}>
            {tr("Siapkan akhir periode", "Prepare period run")}
          </button>
          <button className={button} type="button" disabled={busy} onClick={() => start("schedule")}>
            {tr("Siapkan jadwal", "Prepare schedule")}
          </button>
        </div>}
      </div>
      {problem && <p className="mt-3 rounded-sm bg-danger-wash p-3 text-sm text-danger" role="alert">{problem}</p>}
      {notice && <p className="mt-3 text-sm text-ok" role="status">{notice}</p>}
      {!requests && !problem && <p className="mt-4 text-sm text-pebble">{tr("Memuat pengakuan…", "Loading recognition…")}</p>}
      {requests?.length === 0 && <p className="mt-4 text-sm text-pebble">{tr("Belum ada pengajuan pengakuan.", "No recognition requests yet.")}</p>}
      {!!requests?.length && <ul className="mt-4 divide-y divide-hairline border-y border-hairline">
        {requests.map((row) => <li className="flex flex-wrap justify-between gap-3 py-3 text-sm" key={row.requestId}>
          <div className="min-w-0 space-y-1">
            <p className="font-semibold">{name(row.kind)} · {row.postingDate} · {money(row.amount)} · {status(row.status)}</p>
            <p className="break-words text-xs text-pebble">{row.evidence}</p>
            {row.beginsOn && <p className="text-xs">
              {row.beginsOn} – {row.endsOn} · {tr("Diakui", "Recognized")} {money(row.recognizedAmount)}
            </p>}
            {row.journalId && <p className="break-all text-xs text-pebble">{tr("Jurnal", "Journal")} {row.journalId}</p>}
          </div>
          <div className="flex flex-wrap items-start gap-2">
            {canApprove && row.status === "DRAFT" && row.preparedByUserId !== actor &&
              <button className={primary} type="button" onClick={() => setDecision({ row, approve: true })}>{tr("Tinjau dan setujui", "Review and approve")}</button>}
            {canPrepare && row.status === "DRAFT" && row.preparedByUserId === actor &&
              <button className={button} type="button" onClick={() => setDecision({ row, approve: false })}>{tr("Batalkan pengajuan", "Cancel request")}</button>}
            {canPrepare && row.status === "POSTED" && row.kind !== "REVERSAL" &&
              <button className={button} type="button" onClick={() => setForm({ id: crypto.randomUUID(), mode: "reverse", target: row })}>
                {tr("Siapkan pembalikan", "Prepare reversal")}
              </button>}
          </div>
        </li>)}
      </ul>}
    </section>

    {form && <section className={card} aria-labelledby="recognition-form">
      <h3 id="recognition-form" className="text-sm font-semibold">
        {form.mode === "period" ? name("PERIOD_RUN") : form.mode === "reverse" ? name("REVERSAL") : tr("Jadwal pengakuan", "Recognition schedule")}
      </h3>
      {form.mode === "schedule" && <form className="mt-3 flex max-w-lg items-end gap-2 text-xs" onSubmit={(event) => {
        event.preventDefault();
        setSourceQuery(String(new FormData(event.currentTarget).get("search") ?? "").trim());
      }}>
        <label className="min-w-0 flex-1">{tr("Cari jurnal sumber", "Find source journal")}<input className={field} name="search" /></label>
        <button className={button}>{tr("Cari", "Search")}</button>
      </form>}
      <form key={form.id} className="mt-3 grid gap-3 text-xs sm:grid-cols-2" onSubmit={(event) => {
        event.preventDefault();
        const values = new FormData(event.currentTarget);
        const get = (key: string) => String(values.get(key) ?? "").trim();
        const source = sources.find((item) => item.lineId === get("source"));
        const input: RecognitionInputDto = { requestId: form.id, kind: form.mode === "period" ? "PERIOD_RUN" :
          form.mode === "reverse" ? "REVERSAL" : source?.kind ?? "",
          sourceLineId: form.mode === "schedule" ? source?.lineId ?? null : null,
          periodId: form.mode === "period" ? periodId : null,
          reversesRequestId: form.mode === "reverse" ? form.target.requestId : null,
          beginsOn: form.mode === "schedule" ? get("begins") : null, endsOn: form.mode === "schedule" ? get("ends") : null,
          postingDate: form.mode === "schedule" ? get("posting") : null, evidence: get("evidence") };
        void submit(async () => { await api.prepare(input); setForm(null); }, tr("Pengajuan siap ditinjau.", "Request ready for review."));
      }}>
        {form.mode === "period" && <>
          <label>{tr("Periode pembukuan", "Accounting period")}
            <select className={field} value={periodId} required onChange={(event) => { setPeriodId(event.target.value); setPreview(null); }}>
              <option value="">{tr("Pilih periode terbuka", "Select an open period")}</option>
              {periods.filter((p) => p.status === "OPEN" && Number(p.periodNumber) <= 12).map((p) => <option key={p.periodId} value={p.periodId}>{p.periodCode}</option>)}
            </select>
          </label>
          <div className="flex items-end"><button className={button} type="button" disabled={!periodId || busy} onClick={() =>
            void submit(async () => { setPreview(await api.preview(periodId)); }, "")
          }>{tr("Pratinjau pengakuan", "Preview recognition")}</button></div>
          {preview && <p className="sm:col-span-2 text-sm">{preview.dispatchCount} {tr("baris pengiriman", "dispatch lines")} · {money(preview.goodsAmount)}
            {" · "}{preview.scheduleCount} {tr("jadwal", "schedules")} · {money(preview.scheduleAmount)}</p>}
        </>}
        {form.mode === "schedule" && <>
          <label className="sm:col-span-2 min-w-0">{tr("Baris jurnal sumber", "Source journal line")}
            <select className={field} name="source" required defaultValue="">
              <option value="">{tr("Pilih sumber", "Choose source")}</option>
              {sources.map((item) => <option key={item.lineId} value={item.lineId}>
                {item.reference} · {item.accountCode} · {item.description} · {money(item.amount)} · {name(item.kind)}
              </option>)}
            </select>
          </label>
          <label>{tr("Awal masa manfaat", "Service starts")}<input className={field} name="begins" type="date" required /></label>
          <label>{tr("Akhir masa manfaat", "Service ends")}<input className={field} name="ends" type="date" required /></label>
          <label>{tr("Tanggal pembukuan", "Posting date")}<input className={field} name="posting" type="date" required /></label>
        </>}
        {form.mode === "reverse" && <p className="sm:col-span-2 text-sm">{name(form.target.kind)} · {form.target.postingDate} · {money(form.target.amount)}</p>}
        <label className="sm:col-span-2">{tr("Dasar dan bukti", "Reason and evidence")}
          <input className={field} name="evidence" maxLength={300} required />
        </label>
        <div className="flex flex-wrap gap-2">
          <button className={primary} disabled={busy}>{tr("Simpan pengajuan", "Save request")}</button>
          <button className={button} type="button" onClick={() => setForm(null)}>{tr("Tutup", "Close")}</button>
        </div>
      </form>
    </section>}

    {decision && <section className={card} aria-labelledby="recognition-decision">
      <h3 id="recognition-decision" className="text-sm font-semibold">{decision.approve ? tr("Konfirmasi pembukuan", "Confirm posting") : tr("Konfirmasi pembatalan", "Confirm cancellation")}</h3>
      <p className="mt-3 text-sm">{name(decision.row.kind)} · {decision.row.postingDate} · {money(decision.row.amount)}</p>
      <p className="mt-1 break-words text-xs text-pebble">{decision.row.evidence}</p>
      <form className="mt-3 space-y-3 text-xs" onSubmit={(event) => {
        event.preventDefault();
        const reason = String(new FormData(event.currentTarget).get("reason") ?? "").trim();
        void submit(async () => { await api.decide(decision.row.requestId, decision.approve, reason || null); setDecision(null); },
          decision.approve ? tr("Pengakuan dibukukan.", "Recognition posted.") : tr("Pengajuan dibatalkan.", "Request cancelled."));
      }}>
        {!decision.approve && <label className="block">{tr("Alasan pembatalan", "Cancellation reason")}
          <input className={field} name="reason" maxLength={300} required />
        </label>}
        <div className="flex gap-2">
          <button className={primary} disabled={busy}>{decision.approve ? tr("Bukukan", "Post recognition") : tr("Batalkan", "Cancel")}</button>
          <button className={button} type="button" onClick={() => setDecision(null)}>{tr("Kembali", "Back")}</button>
        </div>
      </form>
    </section>}
  </div>;
}
