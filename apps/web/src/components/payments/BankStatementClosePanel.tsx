"use client";

import { useState } from "react";
import { reconcileBankStatement, type ApiProblemError, type BankStatementDto } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

export function BankStatementClosePanel({ tenantId, entityId, statement, checker, onChanged }: {
  tenantId: string; entityId: string; statement: BankStatementDto; checker: boolean; onChanged: () => Promise<void>;
}) {
  const { locale } = useLocale();
  const id = locale === "id-ID";
  const [reason, setReason] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  async function reconcile() {
    setBusy(true);
    setError("");
    try {
      await reconcileBankStatement(tenantId, entityId, statement.bankStatementId, reason.trim());
      await onChanged();
    } catch (err) {
      setError((err as Partial<ApiProblemError>)?.detail || (id ? "Rekonsiliasi gagal." : "Reconciliation failed."));
    } finally {
      setBusy(false);
    }
  }

  return (
    <article className="grid gap-2 break-words border-b border-hairline p-3 last:border-b-0">
      <h3 className="font-semibold">{statement.statementNumber} · {statement.bankAccountCode}</h3>
      <p>{statement.statementDate} · {id ? "Saldo akhir" : "Closing balance"}: <span className="font-code tabular-nums">{statement.currencyCode} {statement.reconciliation?.ledgerBalance ?? statement.closingBalance}</span></p>
      {statement.reconciliation ? (
        <div>
          <p className="font-semibold">{id ? "Direkonsiliasi dan dibekukan" : "Reconciled and frozen"}</p>
          <p>{statement.reconciliation.reason}</p>
        </div>
      ) : checker ? (
        <form className="grid gap-2 sm:justify-items-start" onSubmit={(e) => { e.preventDefault(); void reconcile(); }}>
          <p>{id ? "Semua baris harus cocok dan saldo buku besar harus sama. Tindakan ini tidak dapat dibatalkan."
            : "Every line must be matched and the posted ledger balance must agree. Freezing is permanent."}</p>
          <label className="grid w-full max-w-xl gap-1">{id ? "Alasan rekonsiliasi" : "Reconciliation reason"}
            <textarea className="rounded-sm border border-control bg-surface p-2 text-ink" maxLength={500} required value={reason} onChange={(e) => setReason(e.target.value)} />
          </label>
          <button className="min-h-9 rounded-sm bg-ink px-3 font-semibold text-canvas disabled:opacity-60" disabled={busy || !reason.trim()}>
            {id ? "Rekonsiliasi dan bekukan" : "Reconcile and freeze"}
          </button>
          {error && <p role="alert" className="text-danger">{error}</p>}
        </form>
      ) : <p>{id ? "Belum direkonsiliasi. Memerlukan izin persetujuan keuangan." : "Not reconciled. Finance approval permission is required."}</p>}
    </article>
  );
}
