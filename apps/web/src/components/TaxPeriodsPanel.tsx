"use client";

import { useEffect, useMemo, useState } from "react";
import { taxPeriodApi, type ApiProblemError, type TaxPeriodDto } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const field = "min-h-10 w-full min-w-0 rounded-sm border border-control px-2 text-sm";
const button = "min-h-10 rounded-sm border border-control px-3 text-sm font-semibold disabled:opacity-50";

export function TaxPeriodsPanel({ tenantId, entityId, actor, permissions }: {
  tenantId: string; entityId: string; actor: string; permissions: string[];
}) {
  const { locale } = useLocale();
  const label = (en: string, id: string) => locale === "id-ID" ? id : en;
  const maker = permissions.includes("finance.config.manage");
  const checker = permissions.includes("finance.period.approve");
  const canRead = maker || checker || permissions.includes("finance.read");
  const api = useMemo(() => taxPeriodApi(tenantId, entityId), [tenantId, entityId]);
  const [rows, setRows] = useState<TaxPeriodDto[]>();
  const [action, setAction] = useState<{ row: TaxPeriodDto; decision: boolean }>();
  const [note, setNote] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  function message(error: unknown) {
    return (error as ApiProblemError).detail ?? (error as Error).message;
  }
  useEffect(() => {
    if (!canRead) return;
    const controller = new AbortController();
    api.list(controller.signal).then((result) => setRows(result.items))
      .catch((error: unknown) => { if (!controller.signal.aborted) setError(message(error)); });
    return () => controller.abort();
  }, [api, canRead]);
  if (!canRead) return null;

  async function apply(save: () => Promise<TaxPeriodDto>) {
    setBusy(true);
    setError("");
    try {
      const saved = await save();
      setRows((previous) => [saved, ...(previous ?? []).filter((p) => p.taxPeriodId !== saved.taxPeriodId)]
        .sort((a, b) => b.startDate.localeCompare(a.startDate)));
      setAction(undefined);
      setNote("");
      return true;
    } catch (error) {
      setError(message(error));
      return false;
    } finally {
      setBusy(false);
    }
  }
  const status = (code: string) => ({
    DRAFT: label("Draft", "Draf"), OPEN: label("Open", "Terbuka"), LOCKED: label("Locked", "Terkunci"),
    REJECTED: label("Rejected", "Ditolak"),
  }[code] ?? code);

  return (
    <section aria-labelledby="tax-period-heading" className="rounded-md border border-hairline bg-surface p-4">
      <h2 id="tax-period-heading" className="text-sm font-semibold">{label("Tax periods", "Periode pajak")}</h2>
      <p className="mt-1 text-xs text-pebble">{label(
        "Separate from the general ledger calendar. Locked dates block tax postings.",
        "Terpisah dari kalender buku besar. Tanggal terkunci memblokir pembukuan pajak.")}</p>
      {maker && <form className="mt-4 grid gap-2 sm:grid-cols-2 xl:grid-cols-4" onSubmit={async (e) => {
        e.preventDefault();
        const form = e.currentTarget;
        const data = new FormData(form);
        const get = (key: string) => String(data.get(key) ?? "");
        if (await apply(() => api.prepare({ code: get("code"), startDate: get("start"), endDate: get("end"), note: get("reason") }))) form.reset();
      }}>
        <label className="text-xs">{label("Period code", "Kode periode")}<input required name="code" maxLength={32} className={field} /></label>
        <label className="text-xs">{label("Start date", "Tanggal mulai")}<input required type="date" name="start" className={field} /></label>
        <label className="text-xs">{label("End date", "Tanggal akhir")}<input required type="date" name="end" className={field} /></label>
        <label className="text-xs">{label("Request reason", "Alasan permintaan")}<input required name="reason" maxLength={300} className={field} /></label>
        <button disabled={busy || !rows} className={button}>{label("Propose period", "Usulkan periode")}</button>
      </form>}
      <ul className="mt-4 divide-y divide-hairline">
        {rows?.map((row) => <li key={row.taxPeriodId} className="grid gap-2 py-3 sm:grid-cols-[1fr_auto]">
          <div className="min-w-0 break-words text-sm">
            <strong>{row.code}</strong> · {status(row.status)}
            <div className="font-code text-xs text-pebble">{row.startDate} — {row.endDate}</div>
            {row.requestedStatus && <div className="mt-1 text-xs">{label("Requested", "Diusulkan")}: {status(row.requestedStatus)} · {row.requestNote}</div>}
            {row.decisionNote && <div className="mt-1 text-xs text-pebble">{row.decisionNote}</div>}
          </div>
          {checker && row.requestedStatus && row.requestedBy !== actor
            ? <button type="button" className={button} disabled={busy} onClick={() => { setNote(""); setAction({ row, decision: true }); }}>{label("Review period", "Tinjau periode")}</button>
            : maker && !row.requestedStatus && (row.status === "OPEN" || row.status === "LOCKED")
              ? <button type="button" className={button} disabled={busy} onClick={() => { setNote(""); setAction({ row, decision: false }); }}>
                {row.status === "OPEN" ? label("Request lock", "Minta kunci") : label("Request reopen", "Minta buka kembali")}
              </button> : null}
        </li>)}
      </ul>
      {rows?.length === 0 && <p className="text-sm text-pebble">{label("No tax periods.", "Belum ada periode pajak.")}</p>}
      {action && <div className="mt-3 grid gap-2 rounded border border-hairline p-3">
        <p className="text-sm font-semibold">{action.row.code}</p>
        <label className="text-xs">{label("Action reason", "Alasan tindakan")}
          <input value={note} onChange={(e) => setNote(e.target.value)} maxLength={300} className={field} />
        </label>
        <div className="flex flex-wrap gap-2">
          <button type="button" className={button} disabled={busy || !note.trim()} onClick={() => apply(() => action.decision
            ? api.decide(action.row.taxPeriodId, { approve: true, version: action.row.version, note: note.trim() })
            : api.request(action.row.taxPeriodId, { status: action.row.status === "OPEN" ? "LOCKED" : "OPEN", note: note.trim() }))}>
            {action.decision ? label("Approve period action", "Setujui tindakan periode") : label("Send request", "Kirim permintaan")}
          </button>
          {action.decision && <button type="button" className={button} disabled={busy || !note.trim()} onClick={() => apply(() =>
            api.decide(action.row.taxPeriodId, { approve: false, version: action.row.version, note: note.trim() }))}>{label("Reject", "Tolak")}</button>}
          <button type="button" className={button} disabled={busy} onClick={() => setAction(undefined)}>{label("Cancel", "Batal")}</button>
        </div>
      </div>}
      {error && <p role="alert" className="mt-2 text-sm text-danger">{error}</p>}
    </section>
  );
}
