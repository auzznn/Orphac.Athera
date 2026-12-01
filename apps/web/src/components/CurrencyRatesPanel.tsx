"use client";

import { useEffect, useMemo, useState } from "react";
import { currenciesApi, type CurrenciesOverviewResponse } from "@/lib/api/currencies";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const btn = "min-h-9 rounded-sm border border-control bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50";
const input = "block min-h-9 w-full rounded-sm border border-control bg-surface px-2.5 text-sm text-ink";

export function CurrencyRatesPanel({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => (locale === "id-ID" ? id : en);
  const api = useMemo(() => currenciesApi(tenantId, entityId), [tenantId, entityId]);

  const [data, setData] = useState<CurrenciesOverviewResponse | null>(null);
  const [ccyCode, setCcyCode] = useState("");
  const [ccyName, setCcyName] = useState("");
  const [ccySymbol, setCcySymbol] = useState("");
  const [fromCcy, setFromCcy] = useState("USD");
  const [rateType, setRateType] = useState("ACCOUNTING");
  const [effectiveDate, setEffectiveDate] = useState("2026-09-01");
  const [rateValue, setRateValue] = useState("");
  const [sourceRef, setSourceRef] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [rev, setRev] = useState(0);

  useEffect(() => {
    let active = true;
    api.getOverview()
      .then((res) => { if (active) { setData(res); setError(""); } })
      .catch((e) => { if (active) setError((e as Error).message); });
    return () => { active = false; };
  }, [api, rev]);

  async function run(fn: () => Promise<unknown>) {
    setBusy(true);
    setError("");
    try { await fn(); setRev((r) => r + 1); }
    catch (e) { setError((e as Error).message); }
    finally { setBusy(false); }
  }

  return (
    <section id="finance-currencies" className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
        <div>
          <h2 className="text-xs font-semibold text-ink">{tr("Mata Uang & Kurs Pertukaran (OD-18)", "Currencies & Exchange Rates (OD-18)")}</h2>
          <p className="mt-0.5 text-xs text-pebble">
            {tr("Kurs akuntansi (kurs tengah BI) dan kurs pajak (KMK) wajib persetujuan independen empat mata.", "Accounting (BI middle) and Tax (KMK) rates require independent four-eyes approval.")}
          </p>
        </div>
        {data && (
          <span className="rounded-sm border border-hairline bg-surface px-2.5 py-1 text-xs font-medium text-ink">
            {tr("Mata Uang Fungsional", "Functional Currency")}: <strong>{data.functionalCurrencyCode}</strong>{" "}
            {data.functionalCurrencyLocked
              ? tr("(Terkunci — sudah ada jurnal)", "(Locked — postings exist)")
              : tr("(Dapat diubah sebelum posting)", "(Editable before first posting)")}
          </span>
        )}
      </div>

      <div className="space-y-5 p-4">
        {error && <p role="alert" className="text-xs text-danger">{error}</p>}

        {data?.canManage && (
          <form
            className="grid gap-3 sm:grid-cols-4"
            onSubmit={(e) => {
              e.preventDefault();
              void run(async () => {
                await api.upsertCurrency({
                  currencyCode: ccyCode.trim().toUpperCase(),
                  name: ccyName.trim(),
                  symbol: ccySymbol.trim(),
                  decimalPlaces: 2,
                });
                setCcyCode("");
                setCcyName("");
                setCcySymbol("");
              });
            }}
          >
            <div className="space-y-1">
              <label htmlFor="ccy-code" className="block text-xs text-pebble">{tr("Kode ISO (3 huruf)", "ISO Code (3 letters)")}</label>
              <input id="ccy-code" className={input} value={ccyCode} onChange={(e) => setCcyCode(e.target.value)} maxLength={3} placeholder="USD" required />
            </div>
            <div className="space-y-1">
              <label htmlFor="ccy-name" className="block text-xs text-pebble">{tr("Nama Mata Uang", "Currency Name")}</label>
              <input id="ccy-name" className={input} value={ccyName} onChange={(e) => setCcyName(e.target.value)} maxLength={120} placeholder="US Dollar" required />
            </div>
            <div className="space-y-1">
              <label htmlFor="ccy-symbol" className="block text-xs text-pebble">{tr("Simbol", "Symbol")}</label>
              <input id="ccy-symbol" className={input} value={ccySymbol} onChange={(e) => setCcySymbol(e.target.value)} maxLength={16} placeholder="$" required />
            </div>
            <div className="flex items-end">
              <button type="submit" className={btn + " w-full"} disabled={busy || ccyCode.trim().length !== 3 || !ccyName.trim() || !ccySymbol.trim()}>
                {tr("Simpan Mata Uang", "Save Currency")}
              </button>
            </div>
          </form>
        )}

        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead>
              <tr className="border-b border-hairline text-pebble">
                <th className="py-2 pr-3">{tr("Kode", "Code")}</th>
                <th className="py-2 pr-3">{tr("Nama", "Name")}</th>
                <th className="py-2 pr-3">{tr("Simbol", "Symbol")}</th>
                <th className="py-2 pr-3">{tr("Status", "Status")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {(data?.currencies ?? []).map((c) => (
                <tr key={c.currencyCode}>
                  <td className="py-2 pr-3 font-mono font-semibold text-ink">{c.currencyCode}</td>
                  <td className="py-2 pr-3 text-ink">{c.name}</td>
                  <td className="py-2 pr-3 text-pebble">{c.symbol}</td>
                  <td className="py-2 pr-3 text-pebble">{c.status}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {data && (
          <form
            className="grid gap-3 border-t border-hairline pt-4 sm:grid-cols-6"
            onSubmit={(e) => {
              e.preventDefault();
              void run(async () => {
                await api.createRate({
                  fromCurrencyCode: fromCcy.trim().toUpperCase(),
                  toCurrencyCode: data.functionalCurrencyCode,
                  rateType,
                  effectiveDate,
                  rate: Number(rateValue),
                  sourceReference: sourceRef.trim(),
                });
                setRateValue("");
                setSourceRef("");
              });
            }}
          >
            <div className="space-y-1">
              <label htmlFor="fx-from" className="block text-xs text-pebble">{tr("Dari Mata Uang", "From Currency")}</label>
              <input id="fx-from" className={input} value={fromCcy} onChange={(e) => setFromCcy(e.target.value)} maxLength={3} required />
            </div>
            <div className="space-y-1">
              <label htmlFor="fx-type" className="block text-xs text-pebble">{tr("Jenis Kurs", "Rate Type")}</label>
              <select id="fx-type" className={input} value={rateType} onChange={(e) => setRateType(e.target.value)}>
                <option value="ACCOUNTING">{tr("Akuntansi (BI)", "Accounting (BI)")}</option>
                <option value="TAX">{tr("Pajak (KMK)", "Tax (KMK)")}</option>
              </select>
            </div>
            <div className="space-y-1">
              <label htmlFor="fx-date" className="block text-xs text-pebble">{tr("Tanggal Berlaku", "Effective Date")}</label>
              <input id="fx-date" type="date" className={input} value={effectiveDate} onChange={(e) => setEffectiveDate(e.target.value)} required />
            </div>
            <div className="space-y-1">
              <label htmlFor="fx-rate" className="block text-xs text-pebble">{tr("Nilai Kurs", "Rate")}</label>
              <input id="fx-rate" type="number" step="0.0001" min="0.0001" className={input} value={rateValue} onChange={(e) => setRateValue(e.target.value)} placeholder="16000" required />
            </div>
            <div className="space-y-1">
              <label htmlFor="fx-ref" className="block text-xs text-pebble">{tr("Referensi Sumber", "Source Reference")}</label>
              <input id="fx-ref" className={input} value={sourceRef} onChange={(e) => setSourceRef(e.target.value)} placeholder="BI-MID-2026-09" required />
            </div>
            <div className="flex items-end">
              <button type="submit" className={btn + " w-full"} disabled={busy || !rateValue || !sourceRef.trim()}>
                {tr("Ajukan Kurs", "Submit Rate")}
              </button>
            </div>
          </form>
        )}

        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead>
              <tr className="border-b border-hairline text-pebble">
                <th className="py-2 pr-3">{tr("Pasangan", "Pair")}</th>
                <th className="py-2 pr-3">{tr("Jenis", "Type")}</th>
                <th className="py-2 pr-3">{tr("Berlaku", "Effective")}</th>
                <th className="py-2 pr-3 text-right">{tr("Kurs", "Rate")}</th>
                <th className="py-2 pr-3">{tr("Sumber", "Source")}</th>
                <th className="py-2 pr-3">{tr("Status", "Status")}</th>
                <th className="py-2">{tr("Aksi", "Action")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {(data?.exchangeRates ?? []).map((r) => (
                <tr key={r.exchangeRateId}>
                  <td className="py-2 pr-3 font-mono font-semibold text-ink">{r.fromCurrencyCode}/{r.toCurrencyCode}</td>
                  <td className="py-2 pr-3 text-pebble">{r.rateType}</td>
                  <td className="py-2 pr-3 font-mono text-pebble">{r.effectiveDate}</td>
                  <td className="py-2 pr-3 text-right font-mono tabular-nums text-ink">{Number(r.rate).toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 6 })}</td>
                  <td className="py-2 pr-3 text-pebble">{r.sourceReference}</td>
                  <td className="py-2 pr-3 text-pebble">{r.status}</td>
                  <td className="py-2">
                    {r.status === "DRAFT" && data?.canApproveRates && (
                      <div className="flex gap-1.5">
                        <button
                          type="button"
                          className={btn}
                          disabled={busy}
                          onClick={() => void run(() => api.decideRate(r.exchangeRateId, { decision: "APPROVED", reason: "Verified" }))}
                        >
                          {tr("Setujui", "Approve")}
                        </button>
                        <button
                          type="button"
                          className={btn}
                          disabled={busy}
                          onClick={() => void run(() => api.decideRate(r.exchangeRateId, { decision: "REJECTED", reason: "Invalid rate" }))}
                        >
                          {tr("Tolak", "Reject")}
                        </button>
                      </div>
                    )}
                  </td>
                </tr>
              ))}
              {(data?.exchangeRates?.length ?? 0) === 0 && (
                <tr>
                  <td colSpan={7} className="py-3 text-center text-pebble">
                    {tr("Belum ada kurs pertukaran.", "No exchange rates recorded yet.")}
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>
    </section>
  );
}
