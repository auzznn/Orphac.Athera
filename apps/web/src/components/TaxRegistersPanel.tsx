"use client";

import { useEffect, useMemo, useState } from "react";
import { listTaxRegister, taxPeriodApi, taxRegisterCsvUrl, type ApiProblemError,
  type TaxPeriodDto, type TaxRegisterFilter, type TaxRegisterPage } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const field = "min-h-10 w-full min-w-0 rounded-sm border border-control px-2 text-sm";
const button = "inline-flex min-h-10 items-center rounded-sm border border-control px-3 text-sm font-semibold disabled:opacity-50";

export function TaxRegistersPanel({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const { locale } = useLocale();
  const t = (en: string, id: string) => locale === "id-ID" ? id : en;
  const api = useMemo(() => taxPeriodApi(tenantId, entityId), [tenantId, entityId]);
  const [periods, setPeriods] = useState<TaxPeriodDto[]>([]);
  const [periodError, setPeriodError] = useState("");
  const [periodId, setPeriodId] = useState("");
  const [selected, setSelected] = useState("PPN_INPUT");
  const [query, setQuery] = useState<{ register: string; filters: TaxRegisterFilter; page: number }>();
  const [result, setResult] = useState<TaxRegisterPage>();
  const [error, setError] = useState("");
  const message = (err: unknown) => (err as ApiProblemError).detail ?? (err as Error).message;

  useEffect(() => {
    const controller = new AbortController();
    api.list(controller.signal).then(({ items }) => setPeriods(items.filter((row) => row.status === "OPEN" || row.status === "LOCKED")))
      .catch((err: unknown) => { if (!controller.signal.aborted) setPeriodError(message(err)); });
    return () => controller.abort();
  }, [api]);

  useEffect(() => {
    if (!query) return;
    const controller = new AbortController();
    listTaxRegister(tenantId, entityId, query.register, query.filters, query.page, controller.signal)
      .then((data) => { if (!controller.signal.aborted) setResult(data); })
      .catch((err: unknown) => { if (!controller.signal.aborted) setError(message(err)); });
    return () => controller.abort();
  }, [tenantId, entityId, query]);

  const evidenceLabels: Record<string, string> = {
    REQUIRED_MISSING: t("Required, missing", "Wajib, belum ada"),
    SUPPLIED: t("Supplied", "Tersedia"),
    NOT_REQUIRED: t("Not required", "Tidak wajib"),
  };
  const registerLabels: Record<string, string> = {
    PPN_INPUT: t("PPN input", "PPN masukan"),
    PPN_OUTPUT: t("PPN output", "PPN keluaran"),
    PPH_WITHHOLDING: t("PPh withholding", "Pemotongan PPh"),
    EVIDENCE: t("Evidence completeness", "Kelengkapan bukti"),
  };
  function load(next: NonNullable<typeof query>) {
    setResult(undefined);
    setError("");
    setQuery(next);
  }
  const pageNumber = Number(result?.page ?? 1);

  return (
    <section aria-labelledby="tax-register-heading" className="rounded-md border border-hairline bg-surface p-4">
      <h2 id="tax-register-heading" className="text-sm font-semibold">{t("Tax registers", "Register pajak")}</h2>
      <p className="mt-1 text-xs text-pebble">{t("For review and export only. Filing is manual; a supplied reference does not validate evidence.",
        "Hanya untuk peninjauan dan ekspor. Pelaporan dilakukan manual; referensi yang tersedia bukan validasi bukti.")}</p>
      <form className="mt-4 grid gap-2 sm:grid-cols-2 xl:grid-cols-3" onSubmit={(event) => {
        event.preventDefault();
        const data = new FormData(event.currentTarget);
        const get = (key: string) => String(data.get(key) || "");
        const filters: TaxRegisterFilter = periodId ? { periodId } : { from: get("from"), to: get("to") };
        if (selected === "EVIDENCE" && get("evidence")) filters.evidenceStatus = get("evidence");
        load({ register: selected, filters, page: 1 });
      }}>
        <label className="text-xs">{t("Register", "Register")}<select className={field} value={selected} onChange={(e) => setSelected(e.target.value)}>
          {Object.entries(registerLabels).map(([key, name]) => <option key={key} value={key}>{name}</option>)}
        </select></label>
        <label className="text-xs">{t("Published tax period", "Periode pajak terbit")}<select className={field}
          value={periodId} onChange={(e) => setPeriodId(e.target.value)}>
          <option value="">{t("Custom dates", "Rentang tanggal")}</option>
          {periods.map((row) => <option key={row.taxPeriodId} value={row.taxPeriodId}>{row.code}</option>)}
        </select></label>
        {!periodId && <>
          <label className="text-xs">{t("From tax date", "Dari tanggal pajak")}<input type="date" name="from" required className={field} /></label>
          <label className="text-xs">{t("Through tax date", "Sampai tanggal pajak")}<input type="date" name="to" required className={field} /></label>
        </>}
        {selected === "EVIDENCE" && <label className="text-xs">{t("Evidence status", "Status bukti")}<select name="evidence" className={field}>
          <option value="">{t("All statuses", "Semua status")}</option>
          {Object.entries(evidenceLabels).map(([key, name]) => <option key={key} value={key}>{name}</option>)}
        </select></label>}
        <div className="self-end"><button className={button}>{t("Run report", "Jalankan laporan")}</button></div>
      </form>
      {periodError && <p role="alert" className="mt-3 text-sm text-danger">{periodError}</p>}
      {error && <p role="alert" className="mt-3 text-sm text-danger">{error}</p>}
      {query && !result && !error && <p role="status" className="mt-3 text-sm">{t("Loading report…", "Memuat laporan…")}</p>}
      {query && result && <>
        <div className="mt-4 flex flex-wrap items-center justify-between gap-2">
          <h3 className="text-sm font-semibold">{registerLabels[query.register]}</h3>
          <a className={button} href={taxRegisterCsvUrl(tenantId, entityId, query.register, query.filters)} download>{t("Export all CSV", "Ekspor semua CSV")}</a>
        </div>
        {result.items.length === 0 && <p className="mt-3 text-sm">{t("No matching rows.", "Tidak ada baris yang cocok.")}</p>}
        <ul className="mt-2 divide-y divide-hairline">
          {result.items.map((row) => <li key={`${row.register}:${row.sourceType}:${row.rowId}`}
            className="grid gap-2 break-words py-3 text-sm sm:grid-cols-[1.2fr_1fr_1fr]">
            <div className="min-w-0">
              <div>{row.sourceUrl ? <a className="font-semibold underline" href={row.sourceUrl}>{row.sourceNumber}</a> : <strong>{row.sourceNumber}</strong>} · {row.taxDate}</div>
              <div className="text-xs text-pebble">{registerLabels[row.register]} · {row.taxCode} · {row.treatment}</div>
              {row.journalUrl && <a href={row.journalUrl} className="text-xs underline">{t("Journal entry", "Entri jurnal")}</a>}
            </div>
            <div className="min-w-0 font-code tabular-nums">
              <div>{t("Base", "Dasar")}: {row.currency} {row.baseAmount}</div>
              <div>{t("Tax", "Pajak")}: {row.currency} {row.taxAmount}</div>
            </div>
            <div className="min-w-0">
              <div>{evidenceLabels[row.evidenceStatus]}</div>
              <div className="text-xs">{t("Document type", "Jenis dokumen")}: {row.evidenceDocumentType || "—"}</div>
              <div className="text-xs">{t("Reference", "Referensi")}: {row.evidenceReference || "—"}</div>
            </div>
          </li>)}
        </ul>
        <div className="mt-3 flex flex-wrap items-center gap-2">
          <button type="button" className={button} disabled={pageNumber <= 1}
            onClick={() => load({ ...query, page: pageNumber - 1 })}>{t("Previous", "Sebelumnya")}</button>
          <span className="text-xs">{t("Page", "Halaman")} {pageNumber} · {result.totalCount} {t("rows", "baris")}</span>
          <button type="button" className={button} disabled={pageNumber * Number(result.pageSize) >= Number(result.totalCount)}
            onClick={() => load({ ...query, page: pageNumber + 1 })}>{t("Next", "Berikutnya")}</button>
        </div>
      </>}
    </section>
  );
}
