"use client";

import { useEffect, useMemo, useState } from "react";
import {
  dimensionsApi, fetchGlAccounts, fetchPurchaseOrderDetail, fetchPurchaseOrders,
  fetchSalesOrderDetail, fetchSalesOrders, fetchTenantEntities, intercompanyApi,
  type ApiProblemError, type IntercompanyJournalDto, type IntercompanyRegisterDto,
  type LegalEntityDto, type PurchaseOrderSummaryDto, type SalesOrderSummaryDto,
} from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const problemText = (error: unknown) => (error as ApiProblemError).detail ?? (error as Error).message;
const box = "rounded-md border border-hairline bg-surface p-4";
const input = "mt-1 min-h-10 w-full min-w-0 rounded-sm border border-control bg-surface px-2 text-sm";
const button = "min-h-10 rounded-sm border border-control px-3 text-sm font-semibold hover:bg-hover disabled:opacity-50";
const submit = "min-h-10 rounded-sm bg-ink px-3 text-sm font-semibold text-canvas disabled:opacity-50";
type Choice = { id: string; name: string };
type Mode = "journal" | "hierarchy" | "orders" | "correction";
type Options = { accounts: (Choice & { requiresDepartment: boolean })[]; departments: Choice[] };
type Review = IntercompanyJournalDto & { requestId: string; receivableEntityId: string; payableEntityId: string };

export function IntercompanyPanel({ tenantId, entityId, actor, currency }: {
  tenantId: string; entityId: string; actor: string; currency: string;
}) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => locale === "id-ID" ? id : en;
  const api = useMemo(() => intercompanyApi(tenantId, entityId), [tenantId, entityId]);
  const [register, setRegister] = useState<IntercompanyRegisterDto>();
  const [page, setPage] = useState(1);
  const [entities, setEntities] = useState<LegalEntityDto[]>([]);
  const [form, setForm] = useState<{ id: string; mode: Mode; original?: string }>();
  const [counterpart, setCounterpart] = useState("");
  const [options, setOptions] = useState<{ here: Options; there: Options }>();
  const [offsets, setOffsets] = useState({ here: "", there: "" });
  const [orders, setOrders] = useState<{ purchases: PurchaseOrderSummaryDto[]; sales: SalesOrderSummaryDto[] }>();
  const [salesSearch, setSalesSearch] = useState("");
  const [review, setReview] = useState<Review>();
  const [version, setVersion] = useState(0);
  const [busy, setBusy] = useState(false);
  const [success, setSuccess] = useState("");
  const [problem, setProblem] = useState("");
  const [registerProblem, setRegisterProblem] = useState("");
  const current = entities.find((e) => e.legalEntityId === entityId);
  const has = (entity: string, permission: string) => entities.some((e) => e.legalEntityId === entity && e.permissions.includes(permission));
  const name = (id?: string) => entities.find((e) => e.legalEntityId === id)?.name ?? id ?? "—";
  const canPrepare = current?.permissions.includes("finance.journal.post");
  const canConfigure = current?.permissions.includes("finance.config.manage");
  const registerPage = Number(register?.page ?? 1);
  const journalPages = Math.ceil(Number(register?.journalCount ?? 0) / Number(register?.pageSize ?? 25));

  useEffect(() => {
    let live = true;
    fetchTenantEntities(tenantId)
      .then((workspaces) => { if (live) setEntities(workspaces.entities); })
      .catch((error) => { if (live) setProblem(problemText(error)); });
    return () => { live = false; };
  }, [tenantId]);

  useEffect(() => {
    let live = true;
    api.list(page)
      .then((data) => { if (live) { setRegister(data); setRegisterProblem(""); } })
      .catch((error) => { if (live) { setRegister(undefined); setRegisterProblem(problemText(error)); } });
    return () => { live = false; };
  }, [api, page, version]);

  const mode = form?.mode;
  useEffect(() => {
    if (!counterpart || mode !== "journal") return;
    let live = true;
    async function load(id: string): Promise<Options> {
      const [accounts, dimensions] = await Promise.all([fetchGlAccounts(tenantId, id), dimensionsApi(tenantId, id).list()]);
      return {
        accounts: accounts.items.filter((a) => a.allowPosting && a.status === "ACTIVE" && !a.isControlAccount
          && ["GENERAL", "OPERATING_EXPENSE", "SALES_REVENUE"].includes(a.accountCategory))
          .map((a) => ({ id: a.accountId, name: `${a.accountCode} · ${a.name}`,
            requiresDepartment: dimensions.requireDepartmentOnPnl && ["REVENUE", "EXPENSE"].includes(a.accountType) })),
        departments: dimensions.items.filter((d) => d.dimensionType === "DEPARTMENT" && d.status === "ACTIVE" && d.isEligibleForCurrentEntity)
          .map((d) => ({ id: d.dimensionValueId, name: `${d.code} · ${d.name}` })),
      };
    }
    Promise.all([load(entityId), load(counterpart)]).then(([here, there]) => { if (live) setOptions({ here, there }); })
      .catch((error) => { if (live) setProblem(problemText(error)); });
    return () => { live = false; };
  }, [tenantId, entityId, counterpart, mode]);

  useEffect(() => {
    if (!counterpart || mode !== "orders") return;
    let live = true;
    Promise.all([fetchPurchaseOrders(tenantId, entityId, { status: "APPROVED" }),
      fetchSalesOrders(tenantId, counterpart, { status: "APPROVED", search: salesSearch })])
      .then(([p, s]) => { if (live) setOrders({ purchases: p.items, sales: s.items }); })
      .catch((error) => { if (live) setProblem(problemText(error)); });
    return () => { live = false; };
  }, [tenantId, entityId, counterpart, mode, salesSearch]);

  function start(next: Mode, original?: string) {
    setProblem("");
    setSuccess("");
    setReview(undefined);
    setCounterpart("");
    setOptions(undefined);
    setOffsets({ here: "", there: "" });
    setOrders(undefined);
    setSalesSearch("");
    setForm({ id: crypto.randomUUID(), mode: next, original });
  }

  async function mutate(action: () => Promise<unknown>, message: string) {
    setBusy(true);
    setProblem("");
    setSuccess("");
    try {
      await action();
      setForm(undefined);
      setReview(undefined);
      setVersion((v) => v + 1);
      setSuccess(message);
    } catch (error) { setProblem(problemText(error)); }
    finally { setBusy(false); }
  }

  function submitForm(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!form || busy) return;
    const values = new FormData(event.currentTarget);
    const value = (key: string) => String(values.get(key) ?? "").trim();
    void mutate(async () => {
      if (form.mode === "hierarchy") return api.hierarchy(counterpart);
      if (form.mode === "orders") {
        const [po, so] = await Promise.all([
          fetchPurchaseOrderDetail(tenantId, entityId, value("purchase")),
          fetchSalesOrderDetail(tenantId, counterpart, value("sale")),
        ]);
        if (!po.currentApprovedRevisionId || !so.currentApprovedRevisionId)
          throw new Error(tr("Kedua pesanan harus disetujui.", "Both orders must be approved."));
        return api.pair({ pairId: form.id, buyerEntityId: entityId, sellerEntityId: counterpart,
          purchaseOrderId: po.purchaseOrderId, purchaseRevisionId: po.currentApprovedRevisionId,
          salesOrderId: so.salesOrderId, salesRevisionId: so.currentApprovedRevisionId });
      }
      const terms = { requestId: form.id, postingDate: value("date"), reason: value("reason") };
      if (form.mode === "correction") return api.correct(form.original!, terms);
      const receivableHere = value("role") === "receivable";
      return api.prepare({ ...terms,
        receivableEntityId: receivableHere ? entityId : counterpart, payableEntityId: receivableHere ? counterpart : entityId,
        receivableOffsetAccountId: value(receivableHere ? "here" : "there"),
        payableOffsetAccountId: value(receivableHere ? "there" : "here"),
        receivableDepartmentId: value(receivableHere ? "hereDept" : "thereDept") || null,
        payableDepartmentId: value(receivableHere ? "thereDept" : "hereDept") || null,
        transactionCurrency: value("currency").toUpperCase(), transactionAmount: value("amount"),
      });
    }, tr("Perubahan disimpan.", "Changes saved."));
  }

  function select(label: string, key: string, choices: Choice[], required = true, onChange?: (value: string) => void) {
    return <label className="block text-sm">{label}
      <select name={key} className={input} required={required} onChange={onChange && ((e) => onChange(e.target.value))}>
        <option value="">{tr("Pilih", "Select")}</option>
        {choices.map((choice) => <option value={choice.id} key={choice.id}>{choice.name}</option>)}
      </select>
    </label>;
  }

  const candidates = entities.filter((e) => e.legalEntityId !== entityId && e.permissions.includes(
    mode === "journal" ? "finance.journal.post" : "finance.config.manage") && (mode !== "orders" || e.permissions.includes("sales.read")));

  return <div className="space-y-4 text-ink">
    <section className={box} aria-labelledby="intercompany-title">
      <h2 id="intercompany-title" className="text-lg font-semibold">{tr("Antar perusahaan","Intercompany")}</h2>
      <p className="mt-1 text-sm text-pebble">{tr(
        "Kedua entitas menggunakan bulan kalender yang sama. Jurnal dibukukan bersama setelah tinjauan independen.",
        "Both entities use the same calendar month. Journals post together after independent review.")}</p>
      <div className="mt-3 flex flex-wrap gap-2">
        {canPrepare && <button type="button" className={button} onClick={() => start("journal")}>{tr("Siapkan pasangan jurnal", "Prepare journal pair")}</button>}
        {canConfigure && <button type="button" className={button} onClick={() => start("hierarchy")}>{tr("Tetapkan perusahaan induk","Link parent company")}</button>}
        {canConfigure && current?.permissions.includes("procurement.read") && <button type="button" className={button} onClick={() => start("orders")}>
          {tr("Pasangkan PO dan SO", "Link purchase and sales orders")}</button>}
      </div>
      {problem && <p role="alert" className="mt-3 rounded-sm bg-danger-wash p-3 text-sm text-danger">{problem}</p>}
      {success && <p role="status" className="mt-3 text-sm">{success}</p>}
    </section>

    {form && <form key={form.id} className={`${box} space-y-3`} onSubmit={submitForm}>
      {mode !== "correction" && <label className="block text-sm">
        {mode === "hierarchy" ? tr("Perusahaan induk","Parent company") : tr("Perusahaan lawan transaksi","Counterparty company")}
        <select className={input} required value={counterpart} onChange={(e) => {
          setCounterpart(e.target.value); setOptions(undefined); setOffsets({ here: "", there: "" }); setOrders(undefined); setSalesSearch(""); setProblem("");
        }}><option value="">{tr("Pilih perusahaan","Select company")}</option>
          {candidates.map((e) => <option value={e.legalEntityId} key={e.legalEntityId}>{e.code} · {e.name}</option>)}
        </select>
        {candidates.length === 0 && <span className="mt-1 block text-pebble">{tr("Tidak ada perusahaan dengan izin yang diperlukan.","No other company has the required grants.")}</span>}
      </label>}
      {mode === "orders" && counterpart && <label className="block text-sm">{tr("Cari pesanan penjualan", "Search sales orders")}
        <input className={input} type="search" value={salesSearch} onChange={(e) => {
          setOrders(undefined); setSalesSearch(e.target.value);
        }} />
      </label>}
      {mode === "orders" && orders && <div className="grid gap-3 sm:grid-cols-2">
        {select(tr("Pesanan pembelian", "Purchase order"), "purchase", orders.purchases.map((p) => ({
          id: p.purchaseOrderId, name: `${p.poNumber ?? p.draftCode} · ${p.supplierName}`,
        })))}
        {select(tr("Pesanan penjualan", "Sales order"), "sale", orders.sales.map((s) => ({
          id: s.salesOrderId, name: `${s.soNumber ?? s.draftCode} · ${s.customerName}`,
        })))}
      </div>}
      {mode === "journal" && options && <>
        {select(tr("Posisi perusahaan aktif","Active company position"), "role", [
          { id: "receivable", name: tr("Piutang antar perusahaan","Due from counterparty") },
          { id: "payable", name: tr("Utang antar perusahaan","Due to counterparty") },
        ])}
        <div key={counterpart} className="grid gap-3 sm:grid-cols-2">
          {select(tr("Akun lawan perusahaan aktif","Active-company offset account"), "here", options.here.accounts, true,
            (here) => setOffsets((prev) => ({ ...prev, here })))}
          {select(tr("Akun lawan perusahaan pasangan","Counterparty offset account"), "there", options.there.accounts, true,
            (there) => setOffsets((prev) => ({ ...prev, there })))}
          {select(tr("Departemen perusahaan aktif","Active-company department"), "hereDept", options.here.departments,
            options.here.accounts.some((a) => a.id === offsets.here && a.requiresDepartment))}
          {select(tr("Departemen perusahaan pasangan","Counterparty department"), "thereDept", options.there.departments,
            options.there.accounts.some((a) => a.id === offsets.there && a.requiresDepartment))}
          <label className="text-sm">{tr("Mata uang transaksi", "Transaction currency")}
            <input className={input} name="currency" defaultValue={currency} required pattern="[A-Za-z]{3}" />
          </label>
          <label className="text-sm">{tr("Jumlah", "Amount")}
            <input className={input} name="amount" inputMode="decimal" required pattern="[0-9]+([.][0-9]{1,4})?" />
          </label>
        </div>
      </>}
      {(mode === "journal" || mode === "correction") && <div className="grid gap-3 sm:grid-cols-2">
        <label className="text-sm">{tr("Tanggal pembukuan", "Posting date")}<input className={input} name="date" type="date" required /></label>
        <label className="text-sm">{tr("Alasan tercatat", "Recorded reason")}<input className={input} name="reason" required maxLength={300} /></label>
      </div>}
      <div className="flex gap-2">
        <button className={submit} disabled={busy || (mode === "journal" && !options) || (mode === "orders" && !orders)} type="submit">{tr("Simpan", "Save")}</button>
        <button className={button} type="button" onClick={() => setForm(undefined)}>{tr("Batal", "Cancel")}</button>
      </div>
    </form>}

    {review && <section className={box} aria-labelledby="intercompany-review">
      <h3 id="intercompany-review" className="font-semibold">{tr("Tinjau pembukuan kedua perusahaan","Review both sides before posting")}</h3>
      <p className="mt-2 text-sm">{name(review.receivableEntityId)} → {name(review.payableEntityId)} · {review.transactionCurrency} {review.transactionAmount}</p>
      <p className="mt-1 text-sm">{review.postingDate} · {review.reason}</p>
      <dl className="my-2 grid gap-2 text-sm sm:grid-cols-2">
        <div><dt>{tr("Kurs piutang", "Due-from rate")}</dt><dd>{review.receivableRate} {review.receivableFunctionalCurrency}</dd></div>
        <div><dt>{tr("Kurs utang", "Due-to rate")}</dt><dd>{review.payableRate} {review.payableFunctionalCurrency}</dd></div>
      </dl>
      <div className="mt-3 flex flex-wrap gap-2">
        <button className={submit} type="button" disabled={busy} onClick={() => void mutate(() => api.approve(review.requestId),
          tr("Kedua jurnal dibukukan.", "Both journals posted."))}>{tr("Setujui dan bukukan", "Approve and post both journals")}</button>
        <button className={button} type="button" onClick={() => setReview(undefined)}>{tr("Batal", "Cancel")}</button>
      </div>
    </section>}

    <section className={box} aria-labelledby="intercompany-journals">
      <h3 id="intercompany-journals" className="font-semibold">{tr("Pasangan jurnal", "Journal pairs")}</h3>
      {registerProblem ? <p role="alert" className="mt-2 text-sm text-danger">{registerProblem}</p> :
        !register ? <p className="mt-2 text-sm text-pebble">{tr("Memuat register…","Loading record…")}</p> :
        register.journals.length === 0 ? <p className="mt-2 text-sm text-pebble">{tr("Belum ada pasangan jurnal.", "No journal pairs yet.")}</p> :
        <ul className="mt-2 divide-y divide-hairline">{register.journals.map((row) => {
          const { requestId, receivableEntityId, payableEntityId } = row;
          if (!requestId || !receivableEntityId || !payableEntityId) return null;
          const onBoth = (permission: string) => has(receivableEntityId, permission) && has(payableEntityId, permission);
          return <li key={row.requestId} className="flex flex-wrap items-center justify-between gap-2 py-3">
            <div className="min-w-0 break-words text-sm">
              <p className="font-semibold">{name(row.receivableEntityId)} → {name(row.payableEntityId)}</p>
              <p>{row.postingDate} · {row.transactionCurrency} {row.transactionAmount} · {row.reason}</p>
              <p className="text-pebble">{row.withdrawnAtUtc ? tr("Ditarik", "Withdrawn") : row.approvedAtUtc ?
                tr("Dibukukan", "Posted") : tr("Menunggu persetujuan", "Awaiting approval")}</p>
              {row.receivableJournalId && <p className="break-all font-code text-xs text-pebble">{row.receivableJournalId} · {row.payableJournalId}</p>}
            </div>
            {!row.approvedAtUtc && !row.withdrawnAtUtc && row.preparedByUserId !== actor && onBoth("finance.journal.approve") &&
              <button type="button" className={button} onClick={() => {
                setForm(undefined); setReview({ ...row, requestId, receivableEntityId, payableEntityId });
              }}>{tr("Tinjau", "Review")}</button>}
            {!row.approvedAtUtc && !row.withdrawnAtUtc && row.preparedByUserId === actor && onBoth("finance.journal.post") &&
              <button type="button" className={button} disabled={busy} onClick={() => void mutate(() => api.withdraw(requestId),
                tr("Permintaan ditarik.", "Request withdrawn."))}>{tr("Tarik permintaan", "Withdraw request")}</button>}
            {row.approvedAtUtc && !row.reversesRequestId && onBoth("finance.journal.post") &&
              !register.correctedRequestIds?.includes(requestId) &&
              <button type="button" className={button} onClick={() => start("correction", row.requestId)}>{tr("Siapkan koreksi", "Prepare correction")}</button>}
          </li>;
        })}</ul>}
      {journalPages > 1 && <div className="mt-3 flex flex-wrap items-center gap-2 text-sm">
        <button type="button" className={button} disabled={registerPage <= 1}
          onClick={() => setPage(registerPage - 1)}>{tr("Sebelumnya", "Previous")}</button>
        <span>{tr("Halaman", "Page")} {registerPage} / {journalPages}</span>
        <button type="button" className={button} disabled={registerPage >= journalPages}
          onClick={() => setPage(registerPage + 1)}>{tr("Berikutnya", "Next")}</button>
      </div>}
    </section>
    <section className={box} aria-labelledby="intercompany-links">
      <h3 id="intercompany-links" className="font-semibold">{tr("Hierarki dan tautan pesanan", "Hierarchy and order links")}</h3>
      <ul className="mt-2 space-y-2 text-sm">
        {register?.hierarchy.map((row) => <li key={row.childEntityId}>{name(row.childEntityId)} · {tr("Induk", "Parent")}: {name(row.parentEntityId)}</li>)}
        {register?.orders.map((row) => <li key={row.pairId}>
          {name(row.buyerEntityId)} → {name(row.sellerEntityId)}
          <span className="block break-words text-xs text-pebble">
            PO {row.purchaseOrderNumber == null
              ? tr("Rincian terbatas", "Details restricted")
              : `${row.purchaseOrderNumber} · ${tr("Revisi", "Revision")} ${row.purchaseRevisionNumber}`}
          </span>
          <span className="block break-words text-xs text-pebble">
            SO {row.salesOrderNumber == null
              ? tr("Rincian terbatas", "Details restricted")
              : `${row.salesOrderNumber} · ${tr("Revisi", "Revision")} ${row.salesRevisionNumber}`}
          </span>
        </li>)}
        {register && !register.hierarchy.length && !register.orders.length && <li className="text-pebble">{tr("Belum ada tautan.", "No links yet.")}</li>}
      </ul>
    </section>
  </div>;
}
