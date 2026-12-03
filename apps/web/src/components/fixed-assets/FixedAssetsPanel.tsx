"use client";

import { useEffect, useMemo, useState } from "react";
import { dimensionsApi, fixedAssetsApi, type ApiProblemError, type DimensionValueDto, type FixedAssetClassDto,
  type FixedAssetFiscalDto, type FixedAssetHistoryDto, type FixedAssetPolicyDto, type FixedAssetPostingDto,
  type FixedAssetRegisterDto, type FixedAssetSourceDto, type GlAccountDto } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { assetButton, assetCard, assetField, assetPrimary, dataValue, FixedAssetSetup } from "./FixedAssetSetup";

type PostingKind = "DEPRECIATE" | "IMPAIR" | "DISPOSE" | "REVERSE";
type Form = { type: "asset"; id: string } | {
  type: "posting"; id: string; kind: PostingKind; assetId?: string; reversesPostingId?: string; date?: string;
};
type Decision = { type: "asset" | "posting"; id: string; label: string; amount: number | string; approve: boolean };
type Register = { assets: FixedAssetRegisterDto[]; classes: FixedAssetClassDto[]; postings: FixedAssetPostingDto[]; policies: FixedAssetPolicyDto[] };

export function FixedAssetsPanel({
  tenantId, entityId, actor, currency, permissions, accounts,
}: {
  tenantId: string; entityId: string; actor: string; currency: string; permissions: string[]; accounts: GlAccountDto[];
}) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => locale === "id-ID" ? id : en;
  const money = (amount: number | string) => new Intl.NumberFormat(locale, {
    style: "currency", currency, minimumFractionDigits: 0, maximumFractionDigits: 4,
  }).format(Number(amount));
  const canPrepare = permissions.includes("finance.journal.post");
  const canApprove = permissions.includes("finance.journal.approve");
  const canConfigure = permissions.includes("finance.config.manage");
  const api = useMemo(() => fixedAssetsApi(tenantId, entityId), [tenantId, entityId]);
  const [register, setRegister] = useState<Register | null>(null);
  const [departments, setDepartments] = useState<DimensionValueDto[]>([]);
  const [requireDepartment, setRequireDepartment] = useState(false);
  const [sources, setSources] = useState<FixedAssetSourceDto[] | null>(null);
  const [sourceQuery, setSourceQuery] = useState("");
  const [sourceId, setSourceId] = useState("");
  const [assetQuery, setAssetQuery] = useState("");
  const [revision, setRevision] = useState(0);
  const [form, setForm] = useState<Form | null>(null);
  const [decision, setDecision] = useState<Decision | null>(null);
  const [assetId, setAssetId] = useState<string | null>(null);
  const [detail, setDetail] = useState<{ assetId: string; history: FixedAssetHistoryDto[]; fiscal: FixedAssetFiscalDto[] } | null>(null);
  const [problem, setProblem] = useState("");
  const [busy, setBusy] = useState(false);
  const [feedback, setFeedback] = useState("");

  const issue = (error: unknown) => (error as ApiProblemError).detail ?? (error as Error).message;
  const formType = form?.type;

  useEffect(() => {
    let mounted = true;
    Promise.all([api.list(assetQuery), api.classes(), api.postings(), api.policies()])
      .then(([assets, classes, postings, policies]) => {
        if (mounted) setRegister({ assets, classes, postings, policies });
      }).catch((error) => { if (mounted) setProblem(issue(error)); });
    return () => { mounted = false; };
  }, [api, assetQuery, revision]);

  useEffect(() => {
    if (!canPrepare || formType !== "asset") return;
    let mounted = true;
    api.sources(sourceQuery).then((rows) => {
      if (mounted) {
        setSources(rows);
        setSourceId((chosen) => rows.some((row) => row.lineId === chosen) ? chosen : "");
      }
    }).catch((error) => { if (mounted) setProblem(issue(error)); });
    return () => { mounted = false; };
  }, [api, canPrepare, formType, sourceQuery, revision]);

  useEffect(() => {
    if (!canPrepare) return;
    let mounted = true;
    dimensionsApi(tenantId, entityId).list().then((response) => {
      if (mounted) {
        setRequireDepartment(response.requireDepartmentOnPnl);
        setDepartments(response.items.filter((item) => item.dimensionType === "DEPARTMENT" && item.status === "ACTIVE" && item.isEligibleForCurrentEntity));
      }
    }).catch((error) => { if (mounted) setProblem(issue(error)); });
    return () => { mounted = false; };
  }, [canPrepare, tenantId, entityId]);

  useEffect(() => {
    if (!assetId) return;
    let mounted = true;
    Promise.all([api.history(assetId), api.fiscal(assetId)]).then(([history, fiscal]) => {
      if (mounted) setDetail({ assetId, history, fiscal });
    }).catch((error) => { if (mounted) setProblem(issue(error)); });
    return () => { mounted = false; };
  }, [api, assetId, revision]);

  async function submit(action: () => Promise<unknown>, message = tr("Perubahan tersimpan.", "Saved.")) {
    setBusy(true);
    setProblem("");
    setFeedback("");
    try {
      await action();
      setRevision((value) => value + 1);
      setFeedback(message);
    } catch (error) {
      setProblem(issue(error));
    } finally {
      setBusy(false);
    }
  }

  function label(kind: string) {
    return ({
      DEPRECIATE: tr("Penyusutan bulanan", "Monthly depreciation"),
      IMPAIR: tr("Penurunan nilai", "Impairment"),
      DISPOSE: tr("Pelepasan", "Disposal"),
      REVERSE: tr("Pembalikan", "Reversal"),
    } as Record<string, string>)[kind] ?? kind;
  }

  function status(value: string) {
    return ({
      DRAFT: tr("Menunggu persetujuan", "Awaiting approval"),
      POSTED: tr("Dibukukan", "Posted"),
      REVERSED: tr("Dibalik", "Reversed"),
      CANCELLED: tr("Dibatalkan", "Cancelled"),
    } as Record<string, string>)[value] ?? value;
  }

  function newPosting(kind: PostingKind, options: { assetId?: string; reversesPostingId?: string; date?: string } = {}) {
    setForm({ type: "posting", id: crypto.randomUUID(), kind, ...options });
    setProblem("");
  }

  const selected = register?.assets.find((asset) => asset.assetId === assetId);
  const selectedSource = sources?.find((source) => source.lineId === sourceId);

  return (
    <div className="space-y-4">
      <section className={assetCard} aria-labelledby="fixed-asset-heading">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div className="space-y-1">
            <h2 id="fixed-asset-heading" className="text-lg font-semibold">{tr("Daftar aset tetap", "Fixed asset register")}</h2>
            <p className="text-xs text-pebble">{tr("Metode garis lurus dari bulan siap pakai. Nilai residu nol.", "Straight-line depreciation from the ready-for-use month. Zero residual value.")}</p>
          </div>
          {canPrepare && <div className="flex flex-wrap gap-2">
            <button type="button" className={assetPrimary} disabled={busy || !register?.classes.length} onClick={() => {
              setForm({ type: "asset", id: crypto.randomUUID() });
              setProblem("");
            }}>{tr("Siapkan kapitalisasi", "Prepare capitalization")}</button>
            <button type="button" className={assetButton} disabled={busy} onClick={() => newPosting("DEPRECIATE")}>
              {tr("Siapkan penyusutan", "Prepare depreciation")}
            </button>
          </div>}
        </div>
        {problem && <p role="alert" className="mt-3 rounded-sm bg-danger-wash p-3 text-sm text-danger">{problem}</p>}
        {feedback && <p role="status" className="mt-3 text-sm text-ok">{feedback}</p>}
        {!register && !problem && <p role="status" className="mt-4 text-sm text-pebble">{tr("Memuat daftar aset…", "Loading the asset register…")}</p>}
        {register && register.classes.length === 0 && <p className="mt-4 text-sm text-pebble">
          {tr("Siapkan satu kelas aset sebelum kapitalisasi.", "Set up an asset class before preparing capitalization.")}
        </p>}
        {register && <form className="mt-4 flex max-w-md items-end gap-2 text-xs" onSubmit={(event) => {
          event.preventDefault();
          setAssetQuery(dataValue(new FormData(event.currentTarget), "search"));
        }}>
          <label className="flex-1">{tr("Cari kode atau nama aset", "Search asset code or name")}<input name="search" className={assetField} /></label>
          <button className={assetButton}>{tr("Cari", "Search")}</button>
        </form>}
        {register && (register.assets.length ? (
          <div className="mt-4 overflow-x-auto">
            <table className="w-full min-w-[620px] text-left text-sm">
              <caption className="sr-only">{tr("Daftar aset tetap", "Fixed asset register")}</caption>
              <thead className="border-y border-hairline text-xs text-pebble"><tr>
                <th scope="col" className="py-2 pr-2">{tr("Aset", "Asset")}</th>
                <th scope="col" className="py-2 pr-2">{tr("Siap pakai", "Ready for use")}</th>
                <th scope="col" className="py-2 pr-2 text-right">{tr("Nilai perolehan", "Cost")}</th>
                <th scope="col" className="py-2 pr-2 text-right">{tr("Nilai buku", "Carrying value")}</th>
                <th scope="col" className="py-2 pl-2">{tr("Status", "Status")}</th>
              </tr></thead>
              <tbody className="divide-y divide-hairline">
                {register.assets.map((asset) => (
                  <tr key={asset.assetId} className={asset.assetId === assetId ? "bg-canvas" : undefined}>
                    <td className="py-2 pr-2"><button className="min-h-10 text-left underline underline-offset-4" type="button"
                      onClick={() => setAssetId(asset.assetId)}>
                      <span className="font-semibold">{asset.code}</span> · {asset.name}
                    </button></td>
                    <td className="py-2 pr-2">{asset.readyOn}</td>
                    <td className="py-2 pr-2 text-right tabular-nums">{money(asset.cost)}</td>
                    <td className="py-2 pr-2 text-right tabular-nums">{money(asset.carryingAmount)}</td>
                    <td className="py-2 pl-2">{asset.disposed && asset.status !== "REVERSED" ? tr("Dilepas", "Disposed") : status(asset.status)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : <p className="mt-4 text-sm text-pebble">{assetQuery
          ? tr("Tidak ada aset yang cocok.", "No assets match this search.")
          : tr("Belum ada aset tetap di entitas ini.", "No fixed assets are registered in this entity.")}</p>)}
      </section>

      {form?.type === "asset" && <section className={assetCard} aria-labelledby="fixed-asset-capitalization">
        <h3 id="fixed-asset-capitalization" className="text-sm font-semibold">{tr("Siapkan kapitalisasi", "Prepare capitalization")}</h3>
        <form className="mt-3 flex max-w-lg items-end gap-2 text-xs" onSubmit={(event) => {
          event.preventDefault();
          setSourceQuery(dataValue(new FormData(event.currentTarget), "sourceQuery"));
        }}>
          <label className="flex-1">{tr("Cari jurnal atau tagihan", "Find journal or bill")}<input name="sourceQuery" className={assetField} /></label>
          <button className={assetButton}>{tr("Cari sumber", "Find source")}</button>
        </form>
        <form key={form.id} className="mt-3 grid gap-3 text-xs sm:grid-cols-2" onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          const life = dataValue(data, "life");
          void submit(async () => {
            await api.prepare({ requestId: form.id, sourceLineId: sourceId, classId: dataValue(data, "classId"),
              code: dataValue(data, "code"), name: dataValue(data, "name"), readyOn: dataValue(data, "ready"),
              postingDate: dataValue(data, "postingDate"), lifeMonths: life ? Number(life) : null,
              departmentId: dataValue(data, "department") || null, reason: dataValue(data, "reason") });
            setForm(null);
            setAssetId(form.id);
          }, tr("Kapitalisasi siap ditinjau.", "Capitalization is ready for review."));
        }}>
          <label className="sm:col-span-2">{tr("Baris debit sumber", "Source debit line")}
            <select className={assetField} value={sourceId} onChange={(event) => setSourceId(event.target.value)} required>
              <option value="">{!sources ? tr("Memuat sumber…", "Loading sources…") : tr("Pilih baris debit", "Select a debit line")}</option>
              {sources?.map((source) => <option key={source.lineId} value={source.lineId}>
                {source.supplierBillNumber ?? source.journalNumber} · {source.accountCode} · {source.description} · {money(source.functionalAmount)}
              </option>)}
            </select>
          </label>
          {selectedSource && <p className="sm:col-span-2 text-pebble">{selectedSource.journalNumber} · {selectedSource.postingDate} · {money(selectedSource.functionalAmount)}</p>}
          <label>{tr("Kode aset", "Asset code")}<input className={assetField} name="code" maxLength={32} required /></label>
          <label>{tr("Nama aset", "Asset name")}<input className={assetField} name="name" maxLength={160} required /></label>
          <label>{tr("Kelas aset", "Asset class")}
            <select className={assetField} name="classId" required defaultValue="">
              <option value="">{tr("Pilih kelas", "Select class")}</option>
              {register?.classes.map((row) => <option key={row.classId} value={row.classId}>{row.code} · {row.name} · {row.defaultLifeMonths} {tr("bulan", "months")}</option>)}
            </select>
          </label>
          <label>{tr("Umur manfaat tambahan (bulan)", "Override useful life (months)")}
            <input className={assetField} name="life" type="number" min="2" max="1200" step="1" />
          </label>
          <label>{tr("Tanggal siap pakai", "Ready-for-use date")}<input className={assetField} name="ready" type="date" required /></label>
          <label>{tr("Tanggal pembukuan", "Posting date")}<input className={assetField} name="postingDate" type="date" required /></label>
          {(requireDepartment || departments.length > 0) && <label>{tr("Departemen aset", "Asset department")}
            <select className={assetField} name="department" defaultValue="">
              <option value="">{tr("Gunakan departemen sumber jika tersedia", "Use the source department when available")}</option>
              {departments.map((row) => <option key={row.dimensionValueId} value={row.dimensionValueId}>{row.code} · {row.name}</option>)}
            </select></label>}
          <label className="sm:col-span-2">{tr("Dasar kapitalisasi", "Capitalization evidence")}
            <input className={assetField} name="reason" maxLength={300} required />
          </label>
          <div className="flex gap-2"><button className={assetPrimary} disabled={busy}>{tr("Simpan pengajuan", "Save request")}</button>
            <button className={assetButton} type="button" onClick={() => setForm(null)}>{tr("Tutup", "Close")}</button></div>
        </form>
      </section>}

      {form?.type === "posting" && <section className={assetCard} aria-labelledby="fixed-asset-posting">
        <h3 id="fixed-asset-posting" className="text-sm font-semibold">{label(form.kind)}</h3>
        {form.kind === "DEPRECIATE" && <p className="mt-2 text-xs text-pebble">{tr("Pilih hari terakhir bulan pembukuan.", "Use the last day of the accounting month.")}</p>}
        <form key={form.id} className="mt-3 grid gap-3 text-xs sm:grid-cols-2" onSubmit={(event) => {
          event.preventDefault();
          const data = new FormData(event.currentTarget);
          void submit(async () => {
            await api.preparePosting({ requestId: form.id, kind: form.kind, assetId: form.assetId ?? null,
              reversesPostingId: form.reversesPostingId ?? null, postingDate: dataValue(data, "date"),
              amount: dataValue(data, "amount") || "0", reason: dataValue(data, "reason") });
            setForm(null);
          }, tr("Pengajuan siap ditinjau.", "The request is ready for review."));
        }}>
          <label>{tr("Tanggal pembukuan", "Posting date")}<input className={assetField} name="date" type="date" defaultValue={form.date} readOnly={!!form.date} required /></label>
          {(form.kind === "IMPAIR" || form.kind === "DISPOSE") && <label>{form.kind === "IMPAIR"
            ? tr("Nilai penurunan", "Impairment amount") : tr("Hasil pelepasan", "Disposal proceeds")} ({currency})
            <input className={assetField} name="amount" type="number" min={form.kind === "IMPAIR" ? "0.0001" : "0"} step="0.0001" required />
          </label>}
          <label className="sm:col-span-2">{tr("Alasan dan bukti", "Reason and evidence")}
            <input className={assetField} name="reason" maxLength={300} required />
          </label>
          <div className="flex gap-2"><button className={assetPrimary} disabled={busy}>{tr("Simpan pengajuan", "Save request")}</button>
            <button className={assetButton} type="button" onClick={() => setForm(null)}>{tr("Tutup", "Close")}</button></div>
        </form>
      </section>}

      {selected && <section className={assetCard} aria-labelledby="fixed-asset-detail">
        <h3 id="fixed-asset-detail" className="text-sm font-semibold">{selected.code} · {selected.name}</h3>
        <p className="mt-1 text-xs text-pebble">{selected.reason}</p>
        <dl className="mt-3 grid gap-2 text-xs sm:grid-cols-2">
          <div><dt className="text-pebble">{tr("Nilai perolehan", "Cost")}</dt><dd>{money(selected.cost)}</dd></div>
          <div><dt className="text-pebble">{tr("Nilai buku", "Carrying value")}</dt><dd>{money(selected.carryingAmount)}</dd></div>
          <div><dt className="text-pebble">{tr("Akumulasi penyusutan", "Accumulated depreciation")}</dt><dd>{money(selected.accumulatedDepreciation)}</dd></div>
          <div><dt className="text-pebble">{tr("Akumulasi penurunan nilai", "Accumulated impairment")}</dt><dd>{money(selected.accumulatedImpairment)}</dd></div>
          <div><dt className="text-pebble">{tr("Umur manfaat", "Useful life")}</dt><dd>{selected.lifeMonths} {tr("bulan", "months")}</dd></div>
          <div><dt className="text-pebble">{tr("Bulan penyusutan terakhir", "Last depreciation month")}</dt><dd>{selected.depreciatedThrough
            ? new Intl.DateTimeFormat(locale, { month: "long", year: "numeric", timeZone: "UTC" }).format(new Date(selected.depreciatedThrough))
            : "—"}</dd></div>
        </dl>
        <dl className="mt-3 space-y-1 text-xs">
          <div><dt className="text-pebble">{tr("Jurnal sumber", "Source journal")}</dt><dd className="break-all">{selected.sourceJournalId}</dd></div>
          {selected.capitalizationJournalId && <div><dt className="text-pebble">{tr("Jurnal kapitalisasi", "Capitalization journal")}</dt><dd className="break-all">{selected.capitalizationJournalId}</dd></div>}
          {selected.reversalJournalId && <div><dt className="text-pebble">{tr("Jurnal pembalikan", "Reversal journal")}</dt><dd className="break-all">{selected.reversalJournalId}</dd></div>}
        </dl>
        <div className="mt-3 flex flex-wrap gap-2">
          {selected.status === "DRAFT" && canApprove && selected.preparedByUserId !== actor &&
            <button className={assetPrimary} type="button" onClick={() => setDecision({ type: "asset", id: selected.assetId,
              label: selected.code, amount: selected.cost, approve: true })}>{tr("Setujui kapitalisasi", "Approve capitalization")}</button>}
          {selected.status === "DRAFT" && canPrepare && selected.preparedByUserId === actor &&
            <button className={assetButton} type="button" onClick={() => setDecision({ type: "asset", id: selected.assetId,
              label: selected.code, amount: selected.cost, approve: false })}>{tr("Batalkan pengajuan", "Cancel request")}</button>}
          {selected.status === "POSTED" && canPrepare && !selected.disposed && <>
            <button className={assetButton} type="button" onClick={() => newPosting("IMPAIR", { assetId: selected.assetId })}>{label("IMPAIR")}</button>
            <button className={assetButton} type="button" onClick={() => newPosting("DISPOSE", { assetId: selected.assetId })}>{label("DISPOSE")}</button>
            <button className={assetButton} type="button" onClick={() => newPosting("REVERSE", { assetId: selected.assetId, date: selected.postingDate })}>
              {tr("Siapkan pembalikan kapitalisasi", "Prepare capitalization reversal")}
            </button>
          </>}
        </div>
        {detail?.assetId === selected.assetId && detail.history.length > 0 &&
          <ul className="mt-4 divide-y divide-hairline border-y border-hairline" aria-label={tr("Riwayat aset", "Asset history")}>
            {detail.history.map((entry) => <li key={entry.postingId} className="py-2 text-xs">
              <p className="font-semibold">{entry.postingDate} · {label(entry.kind)}</p>
              <p className="break-all text-pebble">{entry.reason}{entry.journalId ? ` · ${entry.journalId}` : ""}</p>
            </li>)}
          </ul>}
        {detail?.assetId === selected.assetId && selected.status === "POSTED" && (
          <details className="mt-4 border-t border-hairline pt-3">
            <summary className="cursor-pointer text-sm font-semibold">{tr("Jadwal penyusutan fiskal", "Fiscal depreciation schedule")}</summary>
            <p className="mt-2 text-xs text-pebble">{tr("Catatan untuk tinjauan pajak. Tidak dibukukan ke buku besar.", "Records for tax review. The schedule makes no ledger postings.")}</p>
            {detail.fiscal.map((row) => <p key={row.fiscalRowId} className="mt-2 text-xs">{row.fiscalYear} · {row.groupCode} · {row.annualRatePercent}% · {money(row.amount)} · {tr("Belum ditinjau", "Unreviewed")} · {row.evidenceReference}</p>)}
            {canConfigure && <form className="mt-3 grid gap-3 text-xs sm:grid-cols-2" onSubmit={(event) => {
              event.preventDefault();
              const fiscalForm = event.currentTarget;
              const data = new FormData(fiscalForm);
              void submit(async () => {
                await api.createFiscalRow(selected.assetId, { fiscalYear: Number(dataValue(data, "year")),
                  groupCode: dataValue(data, "group"), annualRatePercent: dataValue(data, "rate"),
                  amount: dataValue(data, "amount"), evidenceReference: dataValue(data, "evidence") });
                fiscalForm.reset();
              });
            }}>
              <label>{tr("Tahun fiskal", "Fiscal year")}<input className={assetField} name="year" type="number" min="1900" max="9999" required /></label>
              <label>{tr("Kode kelompok", "Group code")}<input className={assetField} name="group" maxLength={32} required /></label>
              <label>{tr("Tarif tahunan (%)", "Annual rate (%)")}<input className={assetField} name="rate" type="number" min="0" max="100" step="0.000001" required /></label>
              <label>{tr("Nilai penyusutan fiskal", "Fiscal depreciation amount")} ({currency})<input className={assetField} name="amount" type="number" min="0" step="0.0001" required /></label>
              <label className="sm:col-span-2">{tr("Referensi bukti", "Evidence reference")}<input className={assetField} name="evidence" maxLength={300} required /></label>
              <div><button className={assetPrimary} disabled={busy}>{tr("Catat jadwal", "Record schedule")}</button></div>
            </form>}
          </details>
        )}
      </section>}

      {register && register.postings.length > 0 && <section className={assetCard} aria-labelledby="fixed-asset-requests">
        <h3 id="fixed-asset-requests" className="text-sm font-semibold">{tr("Pengajuan penyusutan dan penyesuaian", "Depreciation and adjustment requests")}</h3>
        <ul className="mt-3 divide-y divide-hairline border-y border-hairline">
          {register.postings.map((row) => <li key={row.postingId} className="flex flex-wrap justify-between gap-2 py-2 text-xs">
            <div>
              <p className="font-semibold">{label(row.kind)} · {row.postingDate} · {money(row.impactAmount)} · {status(row.status)}</p>
              <p className="break-all text-pebble">{row.assetCount} {tr("aset", "assets")} · {row.reason}{row.journalId ? ` · ${row.journalId}` : ""}</p>
            </div>
            {row.status === "DRAFT" && canApprove && row.preparedByUserId !== actor &&
              <button className={assetPrimary} type="button" onClick={() => setDecision({ type: "posting", id: row.postingId,
                label: label(row.kind), amount: row.impactAmount, approve: true })}>{tr("Setujui pembukuan", "Approve posting")}</button>}
            {row.status === "DRAFT" && canPrepare && row.preparedByUserId === actor &&
              <button className={assetButton} type="button" onClick={() => setDecision({ type: "posting", id: row.postingId,
                label: label(row.kind), amount: row.impactAmount, approve: false })}>{tr("Batalkan pengajuan", "Cancel request")}</button>}
            {row.status === "POSTED" && row.kind !== "REVERSE" && canPrepare &&
              <button className={assetButton} type="button" onClick={() => newPosting("REVERSE", { reversesPostingId: row.postingId, date: row.postingDate })}>
                {tr("Siapkan pembalikan", "Prepare reversal")}
              </button>}
          </li>)}
        </ul>
      </section>}

      {decision && <section className={assetCard} aria-labelledby="fixed-asset-decision">
        <h3 id="fixed-asset-decision" className="text-sm font-semibold">{decision.approve
          ? tr("Konfirmasi persetujuan", "Confirm approval") : tr("Konfirmasi pembatalan", "Confirm cancellation")}</h3>
        <p className="mt-2 text-sm">{decision.label} · {money(decision.amount)}</p>
        <form className="mt-3 space-y-3 text-xs" onSubmit={(event) => {
          event.preventDefault();
          const reason = dataValue(new FormData(event.currentTarget), "reason");
          void submit(async () => {
            const body = { approve: decision.approve, reason: reason || null };
            if (decision.type === "asset") await api.decide(decision.id, body);
            else await api.decidePosting(decision.id, body);
            setDecision(null);
          });
        }}>
          {!decision.approve && <label className="block">{tr("Alasan pembatalan", "Cancellation reason")}
            <input className={assetField} name="reason" required maxLength={300} />
          </label>}
          <div className="flex gap-2"><button className={assetPrimary} disabled={busy}>{decision.approve ? tr("Bukukan", "Post transaction") : tr("Batalkan pengajuan", "Cancel request")}</button>
            <button className={assetButton} type="button" onClick={() => setDecision(null)}>{tr("Kembali", "Back")}</button></div>
        </form>
      </section>}

      {register && canConfigure && <FixedAssetSetup api={api} accounts={accounts} currency={currency} classes={register.classes}
        policies={register.policies} busy={busy} money={money} tr={tr} submit={(action) => void submit(action)} />}
    </div>
  );
}
