"use client";

import { useEffect, useMemo, useState } from "react";
import {
  inventoryCostingApi,
  type ApiProblemError,
  type LandedCostChoicesDto,
  type LandedCostDetailDto,
  type LandedCostVoucherDto,
} from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const field = "mt-1 min-h-9 w-full rounded-sm border border-control bg-surface px-2 text-sm";
const button = "min-h-9 rounded-sm border border-control bg-surface px-3 text-xs font-semibold hover:bg-canvas disabled:opacity-50";

export function LandedCostPanel({
  tenantId, entityId, currency, canPrepare, canApprove,
}: {
  tenantId: string;
  entityId: string;
  currency: string;
  canPrepare: boolean;
  canApprove: boolean;
}) {
  const { locale } = useLocale();
  const label = (id: string, en: string) => locale === "id-ID" ? id : en;
  const money = (amount: string | number | null | undefined) => amount == null ? "—" :
    new Intl.NumberFormat(locale, { style: "currency", currency, maximumFractionDigits: 4 }).format(Number(amount));
  const api = useMemo(() => inventoryCostingApi(tenantId, entityId), [tenantId, entityId]);
  const [vouchers, setVouchers] = useState<LandedCostVoucherDto[] | null>(null);
  const [detail, setDetail] = useState<LandedCostDetailDto | null>(null);
  const [choices, setChoices] = useState<LandedCostChoicesDto | null>(null);
  const [mode, setMode] = useState<"prepare" | "correct" | null>(null);
  const [sourceBillId, setSourceBillId] = useState("");
  const [postingDate, setPostingDate] = useState("");
  const [basis, setBasis] = useState("QUANTITY");
  const [evidence, setEvidence] = useState("");
  const [billSearch, setBillSearch] = useState("");
  const [receiptSearch, setReceiptSearch] = useState("");
  const [selected, setSelected] = useState<Record<string, { summary: string; weight: string }>>({});
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState("");
  const [notice, setNotice] = useState("");

  useEffect(() => {
    let active = true;
    api.landedCosts().then((data) => { if (active) setVouchers(data); })
      .catch((error: ApiProblemError) => { if (active) setProblem(error.detail); });
    return () => { active = false; };
  }, [api]);

  useEffect(() => {
    if (mode !== "prepare") return;
    let active = true;
    const timer = window.setTimeout(() => {
      api.landedCostChoices({ billSearch, receiptSearch }).then((data) => {
        if (active) setChoices(data);
      }).catch((error: ApiProblemError) => { if (active) setProblem(error.detail); });
    }, 200);
    return () => { active = false; window.clearTimeout(timer); };
  }, [api, mode, billSearch, receiptSearch]);

  async function run(action: () => Promise<void>) {
    setBusy(true);
    setProblem("");
    setNotice("");
    try {
      await action();
    } catch (error) {
      setProblem((error as ApiProblemError).detail ?? (error as Error).message);
    } finally {
      setBusy(false);
    }
  }

  function start(nextMode: "prepare" | "correct") {
    setMode(nextMode);
    setPostingDate("");
    setEvidence("");
    setSourceBillId("");
    setBillSearch("");
    setReceiptSearch("");
    setChoices(null);
    setSelected({});
    setBasis("QUANTITY");
    setProblem("");
    setNotice("");
  }

  async function submit() {
    const dateAndEvidence = { postingDate, evidence: evidence.trim() };
    const result = mode === "correct" && detail ? await api.prepareLandedCostCorrection(detail.voucher.voucherId, dateAndEvidence) :
      await api.prepareLandedCost({ ...dateAndEvidence, sourceBillId, basis, receipts: Object.entries(selected).map(([receiptLineId, entry]) =>
        ({ receiptLineId, verifiedWeight: basis === "WEIGHT" ? entry.weight : null })) });
    setDetail(result);
    setMode(null);
    setVouchers(await api.landedCosts());
    setNotice(label("Draf siap untuk pemeriksaan terpisah.", "Draft ready for independent review."));
  }

  const basisLabel = (value: string) => ({
    QUANTITY: label("Kuantitas dasar", "Base quantity"),
    VALUE: label("Nilai penerimaan", "Receipt value"),
    WEIGHT: label("Berat terverifikasi (kg)", "Verified weight (kg)"),
  })[value] ?? value;

  return (
    <section aria-labelledby="landed-cost-heading" className="space-y-3 rounded-md border border-hairline bg-surface p-4 text-xs">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="landed-cost-heading" className="font-semibold text-ink">{label("Alokasi biaya perolehan", "Landed cost allocations")}</h2>
        {canPrepare && <button type="button" className={button} disabled={busy || mode === "prepare"} onClick={() => start("prepare")}>{label("Siapkan alokasi", "Prepare allocation")}</button>}
      </div>
      {problem && <p role="alert" className="text-danger">{problem}</p>}
      {notice && <p role="status" className="text-ok">{notice}</p>}
      {mode && (
        <form className="space-y-3 rounded-sm border border-hairline p-3" onSubmit={(event) => { event.preventDefault(); void run(submit); }}>
          {mode === "correct" && <p className="text-pebble">{label("Koreksi mengembalikan biaya ke akun sumber dan mencatat dampak pada stok saat ini.", "The correction restores the source expense and accounts for current stock coverage.")}</p>}
          {mode === "prepare" && (
            <>
              <div className="grid gap-3 sm:grid-cols-2">
                <label>{label("Cari tagihan", "Find a bill")}<input className={field} type="search" value={billSearch} onChange={(event) => setBillSearch(event.target.value)} /></label>
                <label>{label("Tagihan biaya sumber", "Source expense bill")}
                  <select className={field} required value={sourceBillId} onChange={(event) => setSourceBillId(event.target.value)}>
                    <option value="">{label("Pilih tagihan non-PO yang sudah dibukukan", "Select a posted non-PO bill")}</option>
                    {choices?.bills.map((bill) => <option key={bill.billId} value={bill.billId}>{bill.billNumber} · {bill.supplierInvoiceNumber}</option>)}
                  </select>
                </label>
                <label>{label("Dasar alokasi", "Allocation basis")}
                  <select className={field} value={basis} onChange={(event) => setBasis(event.target.value)}>
                    {["QUANTITY", "VALUE", "WEIGHT"].map((value) => <option key={value} value={value}>{basisLabel(value)}</option>)}
                  </select>
                </label>
                <label>{label("Cari penerimaan atau barang", "Find receipt or item")}<input className={field} type="search" value={receiptSearch} onChange={(event) => setReceiptSearch(event.target.value)} /></label>
              </div>
              <fieldset className="rounded-sm border border-hairline p-2">
                <legend className="px-1 font-semibold">{label("Baris penerimaan bernilai", "Valued receipt lines")}</legend>
                <div className="max-h-40 space-y-1 overflow-auto">
                  {choices?.receipts.map((receipt) => {
                    const summary = `${receipt.receiptNumber} · ${receipt.itemCode} · ${receipt.receiptDate} · ${receipt.baseQuantity} ${receipt.baseUom}`;
                    return <label className="flex min-h-8 items-center gap-2" key={receipt.receiptLineId}>
                      <input type="checkbox" checked={!!selected[receipt.receiptLineId]} onChange={(event) => {
                        const checked = event.target.checked;
                        setSelected((previous) => {
                          const next = { ...previous };
                          if (checked) next[receipt.receiptLineId] = { summary, weight: "" };
                          else delete next[receipt.receiptLineId];
                          return next;
                        });
                      }} />
                      {summary}
                    </label>;
                  })}
                  {choices?.receipts.length === 0 && <p className="text-pebble">{label("Tidak ada penerimaan yang cocok.", "No matching receipts.")}</p>}
                </div>
              </fieldset>
              {Object.keys(selected).length > 0 && (
                <ul className="divide-y divide-hairline">
                  {Object.entries(selected).map(([id, entry]) => (
                    <li key={id} className="flex flex-wrap items-center justify-between gap-2 py-1">
                      <span>{entry.summary}</span>
                      <div className="flex items-center gap-2">
                        {basis === "WEIGHT" && <label>{label("Berat (kg)", "Weight (kg)")}
                          <input className={field} type="number" inputMode="decimal" min="0.000001" step="0.000001" required value={entry.weight}
                            onChange={(event) => setSelected((previous) => ({ ...previous, [id]: { ...entry, weight: event.target.value } }))} />
                        </label>}
                        <button className={button} type="button" onClick={() => setSelected(({ [id]: removed, ...rest }) => { void removed; return rest; })}>{label("Hapus", "Remove")}</button>
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </>
          )}
          <div className="grid gap-3 sm:grid-cols-[auto_1fr]">
            <label>{label("Tanggal pembukuan", "Posting date")}<input className={field} type="date" required value={postingDate} onChange={(event) => setPostingDate(event.target.value)} /></label>
            <label>{mode === "correct" ? label("Alasan koreksi", "Correction reason") : label("Bukti kelayakan biaya", "Charge eligibility evidence")}
              <input className={field} required maxLength={300} value={evidence} onChange={(event) => setEvidence(event.target.value)} />
            </label>
          </div>
          <div className="flex gap-2">
            <button className={button} type="submit" disabled={busy || (mode === "prepare" && Object.keys(selected).length === 0)}>{label("Simpan draf", "Save draft")}</button>
            <button className={button} type="button" disabled={busy} onClick={() => setMode(null)}>{label("Batal", "Cancel")}</button>
          </div>
        </form>
      )}
      {vouchers === null && !problem && <p role="status" className="text-pebble">{label("Memuat alokasi…", "Loading allocations…")}</p>}
      {vouchers?.length === 0 && <p className="text-pebble">{label("Belum ada alokasi biaya perolehan.", "No landed cost allocations yet.")}</p>}
      {vouchers && vouchers.length > 0 && <ul className="divide-y divide-hairline border-t border-hairline">
        {vouchers.map((voucher) => <li key={voucher.voucherId} className="flex flex-wrap items-center justify-between gap-2 py-2">
          <div>
            <p className="font-semibold">{voucher.postingDate} · {money(voucher.amount)} · {basisLabel(voucher.basis)}{voucher.correctsVoucherId ? ` · ${label("Koreksi", "Correction")}` : ""}</p>
            <p className="text-pebble">{voucher.evidence} · {voucher.status === "POSTED" ? label("Dibukukan", "Posted") : label("Draf", "Draft")}</p>
          </div>
          <button type="button" className={button} disabled={busy}
            onClick={() => void run(async () => { setMode(null); setDetail(await api.landedCost(voucher.voucherId)); })}>
            {label("Periksa", "Inspect")}
          </button>
        </li>)}
      </ul>}
      {detail && (
        <section className="space-y-2 rounded-sm border border-hairline p-3" aria-label={label("Rincian alokasi", "Allocation details")}>
          <div className="flex flex-wrap items-center justify-between gap-2">
            <h3 className="font-semibold">{label("Rincian alokasi", "Allocation details")} · {money(detail.voucher.amount)}</h3>
            <button className={button} type="button" onClick={() => { setDetail(null); setMode(null); }}>{label("Tutup rincian", "Close details")}</button>
          </div>
          <p>{detail.sourceBillNumber} · {detail.supplierInvoiceNumber}</p>
          <p>{detail.voucher.evidence}</p>
          {detail.voucher.journalId && <p className="font-code break-all">{label("Jurnal", "Journal")} {detail.voucher.journalId}</p>}
          <div className="overflow-x-auto">
            <table className="w-full text-left">
              <thead><tr className="text-pebble">
                <th className="pr-2" scope="col">{label("Penerimaan", "Receipt")}</th>
                <th className="pr-2 text-right" scope="col">{label("Stok", "On hand")}</th>
                <th className="pr-2 text-right" scope="col">{label("Dalam perjalanan", "In transit")}</th>
                <th className="pr-2 text-right" scope="col">{label("Beban", "Expense")}</th>
                <th className="text-right" scope="col">{label("Varians", "Variance")}</th>
              </tr></thead>
              <tbody className="divide-y divide-hairline">{detail.lines.map((line) => <tr key={line.lineId}>
                <td className="py-1 pr-2 font-code">{line.receiptNumber} · {line.itemCode}</td>
                <td className="pr-2 text-right">{money(line.onHandAmount)}</td><td className="pr-2 text-right">{money(line.inTransitAmount)}</td>
                <td className="pr-2 text-right">{money(line.expenseAmount)}</td><td className="text-right">{money(line.standardVarianceAmount)}</td>
              </tr>)}</tbody>
            </table>
          </div>
          {canApprove && detail.voucher.status === "DRAFT" && (
            <button className={button} type="button" disabled={busy} onClick={() => void run(async () => {
              setDetail(await api.approveLandedCost(detail.voucher.voucherId));
              setVouchers(await api.landedCosts());
              setNotice(label("Alokasi telah dibukukan.", "Allocation posted."));
            })}>{label("Setujui dan bukukan", "Approve and post")}</button>
          )}
          {canPrepare && detail.voucher.status === "POSTED" && !detail.voucher.correctsVoucherId &&
            !vouchers?.some((voucher) => voucher.correctsVoucherId === detail.voucher.voucherId) && (
            <button className={button} type="button" disabled={busy || mode === "correct"} onClick={() => start("correct")}>{label("Siapkan koreksi", "Prepare correction")}</button>
          )}
        </section>
      )}
    </section>
  );
}
