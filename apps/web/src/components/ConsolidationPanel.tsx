"use client";

import { useEffect, useMemo, useState } from "react";
import { consolidationApi, fetchGlAccounts, type ApiProblemError, type ConsolidationInputDto,
  type ConsolidationPackageDto, type ConsolidationRegisterDto, type ConsolidationReportDto, type ConsolidationWorkspaceDto } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const sheet = "space-y-4 rounded-md border border-hairline bg-surface p-4";
const field = "min-h-10 w-full rounded-sm border border-control bg-surface px-2";
const button = "min-h-10 rounded-sm border border-control px-3 text-sm font-semibold disabled:opacity-50";
const primary = "min-h-10 rounded-sm bg-ink px-3 text-sm font-semibold text-canvas disabled:opacity-50";
const problem = (error: unknown) => (error as ApiProblemError).detail ?? (error as Error).message;
const emptyRate = { entityId: "", kind: "CLOSING", date: "", rate: "", evidence: "" };
const sumAmounts = (values: string[]) => {
  const minor = values.reduce((sum, value) => {
    const [whole, fraction = ""] = value.split(".");
    return sum + BigInt(whole || "0") * 10_000n + BigInt(fraction.padEnd(4, "0"));
  }, 0n);
  return `${minor / 10_000n}.${String(minor % 10_000n).padStart(4, "0")}`;
};
type AccountChoices = { id: string; label: string; type: string; category: string }[];
type Acquisition = {
  credit: string;
  debit: string;
  amount: string;
  evidence: string;
  extraEquityLines?: { accountId: string; amount: string }[];
};

export function ConsolidationPanel({ tenantId, entityId, actor, permissions }: {
  tenantId: string; entityId: string; actor: string; permissions: string[];
}) {
  const { locale } = useLocale();
  const t = (en: string, id: string) => locale === "id-ID" ? id : en;
  const api = useMemo(() => consolidationApi(tenantId, entityId), [tenantId, entityId]);
  const maker = permissions.includes("finance.config.manage");
  const reader = permissions.includes("finance.read");
  const approver = permissions.includes("finance.period.approve");
  const [month, setMonth] = useState(() => new Date().toISOString().slice(0, 7));
  const [page, setPage] = useState(1);
  const [version, setVersion] = useState(0);
  const [setup, setSetup] = useState<ConsolidationWorkspaceDto>();
  const [register, setRegister] = useState<ConsolidationRegisterDto>();
  const [setupError, setSetupError] = useState("");
  const [registerError, setRegisterError] = useState("");
  const [actionError, setActionError] = useState("");
  const [busy, setBusy] = useState(false);
  const [packageData, setPackageData] = useState<ConsolidationPackageDto>();
  const [preview, setPreview] = useState<ConsolidationReportDto>();
  const [runId, setRunId] = useState("");
  const [requestId, setRequestId] = useState(() => crypto.randomUUID());
  const [replaces, setReplaces] = useState("");
  const [rates, setRates] = useState<ConsolidationInputDto["rates"]>([]);
  const [ownership, setOwnership] = useState<Record<string, { percent: string; evidence: string }>>({});
  const [acquisitions, setAcquisitions] = useState<Record<string, Acquisition>>({});
  const [accounts, setAccounts] = useState<Record<string, AccountChoices>>({});

  useEffect(() => {
    if (!maker) return;
    let live = true;
    api.setup().then((data) => {
      if (live) setSetup(data);
      if (!live || data.members.length < 2) return;
      void Promise.all(data.members.map(async (m) => {
        const rows = await fetchGlAccounts(tenantId, m.entityId);
        return [m.entityId, rows.items.map((a) => ({ id: a.accountId, label: `${a.accountCode} · ${a.name}`,
          type: a.accountType, category: a.accountCategory }))] as const;
      })).then((rows) => { if (live) setAccounts(Object.fromEntries(rows)); })
        .catch((error) => { if (live) setSetupError(problem(error)); });
    }).catch((error) => { if (live) setSetupError(problem(error)); });
    return () => { live = false; };
  }, [api, maker, tenantId]);

  useEffect(() => {
    if (!reader || !month) return;
    let live = true;
    api.list(`${month}-01`, page).then((data) => { if (live) { setRegister(data); setRegisterError(""); } })
      .catch((error) => { if (live) { setRegister(undefined); setRegisterError(problem(error)); } });
    return () => { live = false; };
  }, [api, month, page, reader, version]);

  const children = setup?.members.filter((m) => m.parentEntityId) ?? [];
  const foreign = setup?.members.filter((m) => m.currency !== setup.currency) ?? [];
  const selected = packageData?.report ?? preview;
  const names = new Map(selected?.members.map((m) => [m.entityId, m.name]) ?? []);
  const canPublish = approver && packageData && !packageData.stale && !packageData.run.publishedAtUtc && actor !== packageData.run.preparedByUserId;
  const pages = Math.max(1, Math.ceil(Number(register?.total ?? 0) / Number(register?.pageSize ?? 25)));
  const amount = (n: string | number) => new Intl.NumberFormat(locale, { maximumFractionDigits: 4, minimumFractionDigits: 4 }).format(n as number | `${number}`);
  const changed = () => { setPreview(undefined); setRequestId(crypto.randomUUID()); };
  const load = async (id: string, review: boolean) => {
    setBusy(true); setActionError("");
    try { const data = await (review ? api.review(id) : api.read(id)); setPackageData(data); setRunId(id); }
    catch (error) { setActionError(problem(error)); }
    finally { setBusy(false); }
  };
  const prepare = async (save: boolean) => {
    setBusy(true); setActionError(""); setPackageData(undefined); setPreview(undefined);
    try {
      const body: ConsolidationInputDto = {
        runId: requestId, month: `${month}-01`, rates, replacesRunId: replaces.trim() || null,
        ownership: children.map((m) => ({ childEntityId: m.entityId, ownershipPercent: ownership[m.entityId]?.percent ?? "",
          evidence: ownership[m.entityId]?.evidence ?? "" })),
        acquisitionEntries: children.map((m) => {
          const a = acquisitions[m.entityId];
          if (!m.parentEntityId || !a?.credit || !a.debit || !a.amount || !a.evidence) throw new Error(t(
            `Complete the acquisition evidence for ${m.name}.`, `Lengkapi bukti akuisisi ${m.name}.`));
          const debits = [{ accountId: a.debit, amount: a.amount }, ...(a.extraEquityLines ?? [])];
          if (debits.some((line) => !line.accountId || !/^(?:\d+(?:\.\d{0,4})?|\.\d{1,4})$/.test(line.amount)
            || !/[1-9]/.test(line.amount))) throw new Error(t(
              "Select an account and enter a positive amount with up to four decimal places for each equity line.",
              "Pilih akun dan masukkan jumlah positif dengan maksimal empat desimal untuk setiap baris ekuitas."));
          const total = sumAmounts(debits.map((line) => line.amount));
          return { reference: `ACQUISITION:${m.entityId}`, evidence: a.evidence,
            lines: [...debits.map((line) => ({ entityId: m.entityId, accountId: line.accountId,
                groupEquityCode: null, debit: line.amount, credit: "0" })),
              { entityId: m.parentEntityId, accountId: a.credit, groupEquityCode: null, debit: "0", credit: total }] };
        }),
      };
      if (save) {
        const data = await api.prepare(body);
        setPackageData(data); setRunId(data.run.runId); setVersion((v) => v + 1);
      } else setPreview(await api.preview(body));
    } catch (error) { setActionError(problem(error)); }
    finally { setBusy(false); }
  };
  const publish = async () => {
    if (!packageData) return;
    setBusy(true); setActionError("");
    try { setPackageData(await api.publish(packageData.run.runId)); setVersion((v) => v + 1); }
    catch (error) { setActionError(problem(error)); }
    finally { setBusy(false); }
  };

  return <div className="space-y-4">
    <section className={sheet}>
      <header><h2 className="font-semibold">{t("Group consolidation", "Konsolidasi grup")}</h2>
        <p className="text-sm text-pebble">{t("Group-only adjustments never post to entity ledgers.", "Penyesuaian grup tidak dibukukan ke buku besar entitas.")}</p></header>
      <label className="block max-w-xs text-sm">{t("Consolidation month", "Bulan konsolidasi")}
        <input className={field} type="month" value={month} onChange={(e) => { setMonth(e.target.value); setPage(1); setRegister(undefined); setPackageData(undefined); changed(); }} />
      </label>
      {registerError && <p role="alert" className="text-sm text-danger">{registerError}</p>}
      {register && <div className="space-y-2">
        <h3 className="text-sm font-semibold">{t("Run history", "Riwayat proses")}</h3>
        {register.runs.length === 0 && <p className="text-sm text-pebble">{t("No packages for this month.", "Belum ada paket untuk bulan ini.")}</p>}
        {register.runs.map((r) => <div key={r.runId} className="flex flex-wrap items-center gap-2 text-sm">
          <button type="button" className={button} disabled={busy} onClick={() => void load(r.runId, false)}>
            {r.publishedAtUtc ? t("Published", "Diterbitkan") : t("Prepared", "Disiapkan")} · <time dateTime={r.preparedAtUtc}>{new Date(r.preparedAtUtc).toLocaleString(locale)}</time>
          </button>
          {maker && r.publishedAtUtc && <button className={button} type="button" onClick={() => { setReplaces(r.runId); changed(); }}>{t("Replace", "Ganti")}</button>}
        </div>)}
        {pages > 1 && <nav className="flex items-center gap-2 text-sm" aria-label={t("Run history pages", "Halaman riwayat")}>
          <button className={button} type="button" disabled={page <= 1} onClick={() => setPage(page - 1)}>{t("Previous", "Sebelumnya")}</button>
          <span>{page} / {pages}</span>
          <button className={button} type="button" disabled={page >= pages} onClick={() => setPage(page + 1)}>{t("Next", "Selanjutnya")}</button>
        </nav>}
      </div>}
      {approver && <form className="flex flex-wrap items-end gap-2" onSubmit={(e) => { e.preventDefault(); void load(runId.trim(), true); }}>
        <label className="w-full max-w-sm text-sm">{t("Run ID to review", "ID proses untuk ditinjau")}
          <input className={field} required pattern="[0-9a-fA-F-]{36}" value={runId} onChange={(e) => setRunId(e.target.value)} />
        </label>
        <button className={button} disabled={busy}>{t("Review package", "Tinjau paket")}</button>
      </form>}
    </section>

    {maker && <section className={sheet}>
      <h3 className="font-semibold">{t("Prepare group close", "Siapkan tutup buku grup")}</h3>
      {setupError && <p role="alert" className="text-danger">{setupError}</p>}
      {setup && <form className="space-y-3 text-sm" onSubmit={(e) => { e.preventDefault(); void prepare(false); }}>
        <p>{t("Presentation currency", "Mata uang penyajian")}: <strong>{setup.currency}</strong> · {setup.members.map((m) => m.name).join(", ")}</p>
        {children.map((m) => {
          const a = acquisitions[m.entityId] ?? { debit: "", credit: "", amount: "", evidence: "" };
          const update = (next: Partial<Acquisition>) => {
            setAcquisitions({ ...acquisitions, [m.entityId]: { ...a, ...next } });
            changed();
          };
          return <fieldset key={m.entityId} className="grid gap-2 rounded border border-hairline p-3 sm:grid-cols-2">
          <legend className="px-1 font-semibold">{m.name}</legend>
          <label>{t("Direct ownership (%)", "Kepemilikan langsung (%)")}
            <input className={field} required type="number" min="50.000001" max="100" step="0.000001" value={ownership[m.entityId]?.percent ?? ""}
              onChange={(e) => { setOwnership({ ...ownership, [m.entityId]: { evidence: ownership[m.entityId]?.evidence ?? "", percent: e.target.value } }); changed(); }} /></label>
          <label>{t("Ownership evidence", "Bukti kepemilikan")}
            <input className={field} required maxLength={500} value={ownership[m.entityId]?.evidence ?? ""}
              onChange={(e) => { setOwnership({ ...ownership, [m.entityId]: { percent: ownership[m.entityId]?.percent ?? "", evidence: e.target.value } }); changed(); }} /></label>
          {(["debit", "credit", "amount", "evidence"] as const).map((key) => {
            if (key === "debit" || key === "credit") {
              const candidates = accounts[(key === "debit" ? m.entityId : m.parentEntityId) ?? ""] ?? [];
              return <label key={key}>{key === "debit" ? t("Subsidiary equity account", "Akun ekuitas anak") : t("Parent investment account", "Akun investasi induk")}
                <select className={field} required value={a[key]} onChange={(e) => update({ [key]: e.target.value })}>
                  <option value="">{t("Select an account", "Pilih akun")}</option>
                  {candidates.filter((c) => key === "debit" ? c.type === "EQUITY" : c.type === "ASSET" && c.category === "GENERAL")
                    .map((c) => <option key={c.id} value={c.id}>{c.label}</option>)}
                </select></label>;
            }
            return <label key={key}>{key === "amount" ? t("Acquisition amount", "Jumlah akuisisi") : t("Acquisition evidence", "Bukti akuisisi")}
              <input className={field} required maxLength={500} type={key === "amount" ? "number" : "text"}
                min={key === "amount" ? "0.0001" : undefined} step={key === "amount" ? "0.0001" : undefined}
              value={a[key]} onChange={(e) => update({ [key]: e.target.value })} /></label>;
          })}
          {(a.extraEquityLines ?? []).map((line, lineIndex) => {
            const candidates = accounts[m.entityId] ?? [];
            return <div key={lineIndex} className="col-span-full grid gap-2 sm:grid-cols-[1fr_12rem_auto]">
              <label>{t("Additional subsidiary equity account", "Akun ekuitas anak tambahan")}
                <select className={field} required value={line.accountId}
                  onChange={(e) => update({ extraEquityLines: (a.extraEquityLines ?? []).map((x, i) => i === lineIndex ? { ...x, accountId: e.target.value } : x) })}>
                  <option value="">{t("Select an account", "Pilih akun")}</option>
                  {candidates.filter((c) => c.type === "EQUITY").map((c) => <option key={c.id} value={c.id}>{c.label}</option>)}
                </select>
              </label>
              <label>{t("Amount", "Jumlah")}
                <input className={field} required type="number" min="0.0001" step="0.0001" value={line.amount}
                  onChange={(e) => update({ extraEquityLines: (a.extraEquityLines ?? []).map((x, i) => i === lineIndex ? { ...x, amount: e.target.value } : x) })} />
              </label>
              <button type="button" className={button} onClick={() => update({ extraEquityLines: (a.extraEquityLines ?? []).filter((_, i) => i !== lineIndex) })}>
                {t("Remove", "Hapus")}
              </button>
            </div>;
          })}
          <button type="button" className={button} onClick={() => {
            const current = a.extraEquityLines ?? [];
            update({ extraEquityLines: [...current, { accountId: "", amount: "" }] });
          }}>{t("Add subsidiary equity line", "Tambah baris ekuitas anak")}</button>
        </fieldset>;
        })}
        {foreign.length > 0 && <fieldset className="space-y-3">
          <legend className="font-semibold">{t("Translation rates", "Kurs translasi")}</legend>
          <p className="text-pebble">{t("Use closing month-end, average month-start, and historical posting dates.", "Gunakan akhir bulan untuk kurs penutup, awal bulan untuk rata-rata, dan tanggal pembukuan untuk historis.")}</p>
          {rates.map((r, i) => {
            const update = (row: typeof r) => { setRates(rates.map((x, index) => index === i ? row : x)); changed(); };
            return <div key={i} className="grid items-end gap-2 rounded border border-hairline p-3 sm:grid-cols-3">
              <label>{t("Rate entity", "Entitas kurs")}<select className={field} required value={r.entityId} onChange={(e) => update({ ...r, entityId: e.target.value })}>
                {foreign.map((m) => <option key={m.entityId} value={m.entityId}>{m.name} · {m.currency}</option>)}
              </select></label>
              <label>{t("Rate type", "Jenis kurs")}<select className={field} value={r.kind} onChange={(e) => update({ ...r, kind: e.target.value })}>
                <option value="CLOSING">{t("Closing", "Penutup")}</option><option value="AVERAGE">{t("Average", "Rata-rata")}</option><option value="HISTORICAL">{t("Historical", "Historis")}</option>
              </select></label>
              <label>{t("Rate date", "Tanggal kurs")}<input className={field} required type="date" value={r.date} onChange={(e) => update({ ...r, date: e.target.value })} /></label>
              <label>{t("Rate", "Kurs")}<input className={field} required type="number" min="0.00000001" step="0.00000001" value={r.rate} onChange={(e) => update({ ...r, rate: e.target.value })} /></label>
              <label>{t("Rate evidence", "Bukti kurs")}<input className={field} required maxLength={500} value={r.evidence} onChange={(e) => update({ ...r, evidence: e.target.value })} /></label>
              <button type="button" className={button} onClick={() => { setRates(rates.filter((_, index) => index !== i)); changed(); }}>{t("Remove rate", "Hapus kurs")}</button>
            </div>;
          })}
          <button type="button" className={button} onClick={() => { setRates([...rates, { ...emptyRate, entityId: foreign[0].entityId }]); changed(); }}>{t("Add rate", "Tambah kurs")}</button>
        </fieldset>}
        <label className="block max-w-sm">{t("Published run ID to replace (optional)", "ID proses terbit untuk diganti (opsional)")}
          <input className={field} pattern="[0-9a-fA-F-]{36}" value={replaces} onChange={(e) => { setReplaces(e.target.value); changed(); }} />
        </label>
        <div className="flex flex-wrap gap-2">
          <button className={button} disabled={busy || !month}>{t("Preview consolidation", "Pratinjau konsolidasi")}</button>
          <button className={primary} type="button" disabled={busy || !preview} onClick={() => void prepare(true)}>{t("Prepare package", "Siapkan paket")}</button>
        </div>
      </form>}
    </section>}
    {actionError && <p role="alert" className="rounded border border-hairline bg-surface p-3 text-sm text-danger">{actionError}</p>}
    {busy && <p role="status" className="text-sm text-pebble">{t("Working…", "Sedang diproses…")}</p>}
    {selected && <section className={sheet}>
      <header className="flex flex-wrap justify-between gap-2">
        <div><h3 className="font-semibold">{t("Consolidated statements", "Laporan konsolidasian")} · {selected.currency}</h3>
          {packageData && <p className="break-all text-xs text-pebble">{t("Run ID", "ID proses")}: {packageData.run.runId}</p>}
        </div>
        {canPublish && <button type="button" className={primary} disabled={busy} onClick={() => void publish()}>{t("Publish group close", "Terbitkan tutup buku grup")}</button>}
      </header>
      <p role="status" className="text-sm">{packageData?.stale
        ? t("Stale — source periods or group membership changed. Historical evidence only.", "Kedaluwarsa — periode atau anggota grup berubah. Hanya bukti historis.")
        : packageData?.run.publishedAtUtc ? t("Published · Reconciled", "Diterbitkan · Direkonsiliasi")
          : t("Unpublished · Reconciled", "Belum diterbitkan · Direkonsiliasi")}</p>
      <div className="grid gap-3 sm:grid-cols-2">
        <Statement title={t("Balance sheet", "Neraca")} rows={[
          [t("Assets", "Aset"), selected.statements.assets], [t("Liabilities", "Liabilitas"), selected.statements.liabilities],
          [t("Equity and earnings — parent", "Ekuitas dan laba — induk"), selected.statements.parentEquity],
          [t("Non-controlling equity", "Ekuitas nonpengendali"), selected.statements.nciEquity],
          [t("CTA in OCI (included in equity)", "CTA pada OCI (termasuk ekuitas)"), selected.statements.translationReserve],
        ]} amount={amount} />
        <Statement title={t("Profit and loss", "Laba rugi")} rows={[
          [t("Revenue", "Pendapatan"), selected.statements.revenue], [t("Expense", "Beban"), selected.statements.expense],
          [t("Profit", "Laba"), selected.statements.profit], [t("Parent profit", "Laba induk"), selected.statements.parentProfit],
          [t("Non-controlling profit", "Laba nonpengendali"), selected.statements.nciProfit],
        ]} amount={amount} />
      </div>
      <details open><summary className="cursor-pointer font-semibold">{t("Trial balance", "Neraca saldo")}</summary>
        <p className="text-sm tabular-nums">{t("Debit / Credit", "Debit / Kredit")}: {amount(selected.statements.trialBalanceDebit)} / {amount(selected.statements.trialBalanceCredit)}</p>
        <div className="overflow-x-auto"><table className="w-full text-left text-sm">
          <thead><tr>{[t("Account", "Akun"), t("Entity", "Entitas"), t("Functional", "Fungsional"), t("Translated", "Ditranslasi"),
            t("Adjustment", "Penyesuaian"), t("Group", "Grup"), t("P&L activity", "Aktivitas laba rugi")].map((h) => <th className="p-2" scope="col" key={h}>{h}</th>)}</tr></thead>
          <tbody>{selected.trialBalance.map((r) => <tr className="border-t border-hairline" key={`${r.entityId}:${r.accountId ?? r.code}`}>
            <th className="p-2 font-medium" scope="row">{r.code} · {r.name}</th><td className="p-2">{names.get(r.entityId ?? "") ?? "—"}</td>
            {[r.functionalEnding, r.translatedEnding, r.adjustmentEnding, r.ending, r.activity].map((v, i) => <td className="p-2 text-right tabular-nums" key={i}>{amount(v)}</td>)}
          </tr>)}</tbody>
        </table></div>
      </details>
      <details><summary className="cursor-pointer font-semibold">{t("Ownership and NCI", "Kepemilikan dan KNP")}</summary>
        <ul className="space-y-1 text-sm">{selected.attribution.map((r) => <li key={r.entityId}>
          {names.get(r.entityId)} · {r.effectiveOwnershipPercent}% · {t("NCI equity", "Ekuitas KNP")} {amount(r.nciNetAssets)} · {t("NCI profit", "Laba KNP")} {amount(r.nciProfit)}
        </li>)}</ul>
      </details>
      <details><summary className="cursor-pointer font-semibold">{t("Translation inputs", "Input translasi")}</summary>
        <ul className="space-y-1 text-sm">{(packageData?.input.rates ?? rates).map((r) => <li key={`${r.entityId}:${r.kind}:${r.date}`}>
          {names.get(r.entityId)} · {r.kind} · {r.date} · {r.rate} · {r.evidence}
        </li>)}</ul>
      </details>
      <details><summary className="cursor-pointer font-semibold">{t("Elimination entries", "Entri eliminasi")} ({selected.eliminationEntries.length})</summary>
        {selected.eliminationEntries.map((entry) => <div key={entry.reference} className="border-t border-hairline py-2 text-sm">
          <p className="break-all font-semibold">{entry.reference}</p><p>{entry.evidence}</p>
          {entry.lines.map((line, i) => <p key={i}>{names.get(line.entityId ?? "")} · {selected.trialBalance.find((r) => r.entityId === line.entityId && r.accountId === line.accountId)?.code}
            {" · "}{t("Debit", "Debit")} {amount(line.debit)} / {t("Credit", "Kredit")} {amount(line.credit)}</p>)}
        </div>)}
      </details>
    </section>}
  </div>;
}

function Statement({ title, rows, amount }: { title: string; rows: [string, string | number][]; amount: (v: string | number) => string }) {
  return <section className="rounded border border-hairline p-3">
    <h4 className="mb-2 font-semibold">{title}</h4>
    <dl className="space-y-1 text-sm">{rows.map(([label, value]) => <div key={label} className="flex justify-between gap-3">
      <dt>{label}</dt><dd className="text-right tabular-nums">{amount(value)}</dd>
    </div>)}</dl>
  </section>;
}
