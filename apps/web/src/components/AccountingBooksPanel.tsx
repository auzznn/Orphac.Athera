"use client";

import { useEffect, useMemo, useState } from "react";
import { accountingBookApi, type AccountingBookDto, type AccountingBookPeriodDto, type ApiProblemError } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const field = "min-h-10 w-full rounded-sm border border-control bg-surface px-2 text-sm";
const button = "min-h-10 rounded-sm border border-control px-3 text-sm font-semibold disabled:opacity-50";
const message = (error: unknown) => (error as ApiProblemError).detail ?? (error as Error).message;

export function AccountingBooksPanel({ tenantId, entityId, permissions, onOpenJournals }: {
  tenantId: string;
  entityId: string;
  permissions: string[];
  onOpenJournals: (book: AccountingBookDto | null) => void;
}) {
  const { locale } = useLocale();
  const t = (en: string, id: string) => locale === "id-ID" ? id : en;
  const api = useMemo(() => accountingBookApi(tenantId, entityId), [tenantId, entityId]);
  const [books, setBooks] = useState<AccountingBookDto[]>([]);
  const [bookId, setBookId] = useState("");
  const [periods, setPeriods] = useState<AccountingBookPeriodDto[]>([]);
  const [periodId, setPeriodId] = useState("");
  const [refresh, setRefresh] = useState(0);
  const [listError, setListError] = useState("");
  const [periodError, setPeriodError] = useState("");
  const [actionError, setActionError] = useState("");
  const [busy, setBusy] = useState(false);
  const [reason, setReason] = useState("");
  const book = books.find((b) => b.bookId === bookId);
  const period = periods.find((p) => p.periodId === periodId);
  const canJournal = permissions.some((p) => ["finance.read", "finance.config.manage", "finance.journal.post", "finance.journal.approve"].includes(p));
  const canClose = permissions.includes("finance.period.approve");

  useEffect(() => {
    let live = true;
    api.list().then(({ items }) => {
      if (!live) return;
      setBooks(items);
      setListError("");
    }).catch((error) => { if (live) setListError(message(error)); });
    return () => { live = false; };
  }, [api, refresh]);

  useEffect(() => {
    if (!bookId) return;
    let live = true;
    api.periods(bookId).then(({ items }) => {
      if (!live) return;
      setPeriods(items);
      setPeriodId((current) => items.some((p) => p.periodId === current) ? current : items[0]?.periodId ?? "");
      setPeriodError("");
    }).catch((error) => { if (live) setPeriodError(message(error)); });
    return () => { live = false; };
  }, [api, bookId, refresh]);

  async function act(work: () => Promise<void>) {
    setBusy(true);
    setActionError("");
    try { await work(); setRefresh((value) => value + 1); }
    catch (error) { setActionError(message(error)); }
    finally { setBusy(false); }
  }

  return (
    <section className="space-y-4 rounded-md border border-hairline bg-surface p-4">
      <div>
        <h2 className="text-base font-semibold">{t("Accounting books", "Buku akuntansi")}</h2>
        <p className="mt-1 text-sm text-pebble">{t("Fiscal adjustments do not change the commercial ledger or its reports.", "Penyesuaian fiskal tidak mengubah buku komersial atau laporannya.")}</p>
      </div>
      {listError && <p role="alert" className="text-sm text-danger">{listError}</p>}
      {actionError && <p role="alert" className="text-sm text-danger">{actionError}</p>}
      <div className="flex flex-wrap items-end gap-3">
        <label className="min-w-0 flex-1 text-sm">
          {t("Accounting book", "Buku akuntansi")}
          <select className={field} value={bookId} disabled={busy} onChange={(event) => {
            setBookId(event.target.value); setPeriods([]); setPeriodId(""); setReason(""); setPeriodError(""); setActionError("");
          }}>
            <option value="">{t("Commercial (default)", "Komersial (utama)")}</option>
            {books.map((row) => <option key={row.bookId} value={row.bookId}>{row.code} · {row.name}</option>)}
          </select>
        </label>
        {canJournal && <button type="button" className={button} onClick={() => onOpenJournals(book ?? null)}>
          {t("Open journal workspace", "Buka ruang kerja jurnal")}
        </button>}
      </div>
      {book && (
        <div className="space-y-3 border-t border-hairline pt-4">
          <h3 className="text-sm font-semibold">{t("Adjustment-book periods", "Periode buku penyesuaian")}</h3>
          {periodError && <p role="alert" className="text-sm text-danger">{periodError}</p>}
          <label className="block max-w-sm text-sm">
            {t("Book period", "Periode buku")}
            <select className={field} value={periodId} disabled={busy} onChange={(event) => { setPeriodId(event.target.value); setReason(""); setActionError(""); }}>
              {!periods.length && <option value="">{t("No periods available", "Tidak ada periode")}</option>}
              {periods.map((row) => <option key={row.periodId} value={row.periodId}>{row.periodCode} · {row.status === "OPEN" ? t("Open", "Terbuka") : t("Closed", "Ditutup")}</option>)}
            </select>
          </label>
          {period?.closeNote && <p className="break-words text-sm text-pebble">{t("Last reason:", "Alasan terakhir:")} {period.closeNote}</p>}
          {canClose && period && <form className="flex flex-wrap items-end gap-3" onSubmit={(event) => {
            event.preventDefault();
            void act(async () => {
              await api.transition(book.bookId, period.periodId, period.status === "OPEN" ? "close" : "reopen", reason.trim());
              setReason("");
            });
          }}>
            <label className="min-w-0 flex-1 text-sm">
              {t("Reason", "Alasan")}
              <input className={field} required maxLength={300} value={reason} onChange={(event) => setReason(event.target.value)} />
            </label>
            <button className={button} disabled={busy || !reason.trim()}>{period.status === "OPEN" ? t("Close book period", "Tutup periode buku") : t("Reopen book period", "Buka kembali periode buku")}</button>
          </form>}
        </div>
      )}
      {permissions.includes("finance.config.manage") && (
        <form className="space-y-3 border-t border-hairline pt-4" onSubmit={(event) => {
          event.preventDefault();
          const form = event.currentTarget;
          const data = new FormData(form);
          void act(async () => {
            const created = await api.create({ code: String(data.get("code")), name: String(data.get("name")) });
            setBooks((current) => [...current.filter((row) => row.bookId !== created.bookId), created]);
            setBookId(created.bookId); setPeriods([]); setPeriodId(""); setReason(""); setPeriodError("");
            form.reset();
          });
        }}>
          <h3 className="text-sm font-semibold">{t("Create an adjustment book", "Buat buku penyesuaian")}</h3>
          <div className="grid gap-3 sm:grid-cols-[1fr_2fr_auto] sm:items-end">
            <label className="text-sm">{t("Book code", "Kode buku")}<input name="code" className={field} required minLength={2} maxLength={32} /></label>
            <label className="text-sm">{t("Book name", "Nama buku")}<input name="name" className={field} required maxLength={120} /></label>
            <button className={button} disabled={busy}>{t("Create adjustment book", "Buat buku penyesuaian")}</button>
          </div>
        </form>
      )}
    </section>
  );
}
