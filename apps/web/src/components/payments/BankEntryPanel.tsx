"use client";

import { useMemo, useState } from "react";
import { bankEntriesApi, dimensionsApi, type ApiProblemError, type BankEntryReview, type DimensionValueDto } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const field = "min-h-9 w-full rounded-sm border border-control bg-surface px-2 text-ink";
const button = "min-h-9 rounded-sm border border-control px-2 font-semibold text-ink disabled:opacity-60";

export function BankEntryPanel({ tenantId, entityId, lineId, actor, maker, checker, onChanged }: {
  tenantId: string; entityId: string; lineId: string; actor: string; maker: boolean; checker: boolean;
  onChanged: () => Promise<void>;
}) {
  const { locale } = useLocale();
  const id = locale === "id-ID";
  const api = useMemo(() => bankEntriesApi(tenantId, entityId, lineId), [tenantId, entityId, lineId]);
  const [open, setOpen] = useState(false);
  const [review, setReview] = useState<BankEntryReview>();
  const [offset, setOffset] = useState("");
  const [reason, setReason] = useState("");
  const [dimensions, setDimensions] = useState<DimensionValueDto[]>([]);
  const [selected, setSelected] = useState<Record<string, string>>({});
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  async function run(action?: () => Promise<unknown>, refreshOverview = false) {
    setBusy(true);
    setError("");
    try {
      await action?.();
      const next = await api.load();
      setReview(next);
      if (!action && maker && (next.suggestedAction === "BANK_CHARGE" || next.suggestedAction === "BANK_INTEREST")) {
        const available = await dimensionsApi(tenantId, entityId).list();
        setDimensions(available.items.filter((item) => item.isEligibleForCurrentEntity && item.status === "ACTIVE"));
      }
      if (action) {
        setOffset("");
        setReason("");
        setSelected({});
      }
      if (refreshOverview) await onChanged();
    } catch (err) {
      setError((err as Partial<ApiProblemError>)?.detail || (id ? "Tidak dapat memuat entri bank." : "Could not load the bank entry."));
    } finally {
      setBusy(false);
    }
  }

  const pending = review?.proposals.find((proposal) => proposal.status === "PENDING");
  const actionLabel = (action: string) => action === "BANK_CHARGE" ? (id ? "Biaya bank" : "Bank charge") : (id ? "Bunga bank" : "Bank interest");
  const statusLabel = (status: string) => status === "APPROVED" ? (id ? "Disetujui" : "Approved")
    : status === "REJECTED" ? (id ? "Ditolak" : "Rejected") : (id ? "Menunggu persetujuan" : "Pending approval");
  return (
    <div className="mt-1 text-left">
      <button type="button" className={button} aria-expanded={open} onClick={() => {
        setOpen(!open);
        if (!open) void run();
      }}>{id ? "Biaya / bunga" : "Charge / interest"}</button>
      {open && (
        <div className="mt-2 grid max-w-full gap-2 rounded-sm border border-hairline bg-canvas p-2" aria-busy={busy}>
          {error && <p role="alert" className="text-danger">{error}</p>}
          {busy && !review && <p role="status">{id ? "Memuat…" : "Loading…"}</p>}
          {review && (
            <>
              <p className="font-code tabular-nums">{review.currencyCode} {review.amount}</p>
              {review.proposals.map((proposal) => {
                const account = review.accounts.find((a) => a.accountId === proposal.offsetAccountId);
                return <div key={proposal.proposalId} className="break-words border-b border-hairline pb-2">
                  <p className="font-semibold">{actionLabel(proposal.action)} · {statusLabel(proposal.status)}</p>
                  <p>{account ? `${account.accountCode} · ${account.accountName}` : proposal.offsetAccountId}</p>
                  {[proposal.departmentId, proposal.branchId, proposal.projectId].filter(Boolean).map((dimension) => {
                    const value = dimensions.find((item) => item.dimensionValueId === dimension);
                    return <p key={dimension}>{value ? `${value.code} · ${value.name}` : dimension}</p>;
                  })}
                  {proposal.decisionReason && <p>{proposal.decisionReason}</p>}
                  {proposal.journalId && <p className="break-all text-pebble">{id ? "Jurnal" : "Journal"}: {proposal.journalId}</p>}
                </div>;
              })}
              {pending && checker && pending.requestedByUserId !== actor ? (
                <>
                  <label className="grid gap-1">{id ? "Alasan keputusan" : "Decision reason"}
                    <textarea className={field} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} />
                  </label>
                  <div className="flex flex-wrap gap-2">
                    <button type="button" className={button} disabled={busy || !reason.trim()} onClick={() => void run(() => api.decide(pending.proposalId, true, reason.trim()), true)}>
                      {id ? "Setujui dan posting" : "Approve and post"}
                    </button>
                    <button type="button" className={button} disabled={busy || !reason.trim()} onClick={() => void run(() => api.decide(pending.proposalId, false, reason.trim()))}>
                      {id ? "Tolak entri" : "Reject entry"}
                    </button>
                  </div>
                </>
              ) : pending ? <p>{id ? "Memerlukan pemeriksa independen." : "An independent checker must decide."}</p> : null}
              {!pending && (review.suggestedAction === "BANK_CHARGE" || review.suggestedAction === "BANK_INTEREST") ? (
                <>
                  <p>{actionLabel(review.suggestedAction)}</p>
                  {maker ? (
                    <form className="grid gap-2" onSubmit={(event) => {
                      event.preventDefault();
                      void run(() => api.propose({ offsetAccountId: offset, departmentId: selected.DEPARTMENT || null,
                        branchId: selected.BRANCH || null, projectId: selected.PROJECT || null }));
                    }}>
                      <label className="grid gap-1">{id ? "Akun lawan" : "Offset account"}
                        <select className={field} required value={offset} onChange={(e) => setOffset(e.target.value)}>
                          <option value="">{id ? "Pilih akun" : "Select account"}</option>
                          {review.accounts.map((a) => <option key={a.accountId} value={a.accountId}>{a.accountCode} · {a.accountName}</option>)}
                        </select>
                      </label>
                      {[
                        ["DEPARTMENT", id ? "Departemen" : "Department"],
                        ["BRANCH", id ? "Cabang" : "Branch"],
                        ["PROJECT", id ? "Proyek" : "Project"],
                      ].map(([kind, label]) => {
                        const options = dimensions.filter((item) => item.dimensionType === kind);
                        return options.length > 0 && <label key={kind} className="grid gap-1">{label}
                          <select className={field} value={selected[kind] ?? ""} onChange={(e) => setSelected({
                            ...selected, [kind]: e.target.value,
                          })}>
                            <option value="">—</option>
                            {options.map((item) => <option key={item.dimensionValueId} value={item.dimensionValueId}>{item.code} · {item.name}</option>)}
                          </select>
                        </label>;
                      })}
                      <button className={button} disabled={busy || !offset}>{id ? "Usulkan entri" : "Propose entry"}</button>
                    </form>
                  ) : <p>{id ? "Anda tidak memiliki izin untuk mengusulkan entri." : "You do not have permission to propose an entry."}</p>}
                </>
              ) : !review.proposals.length ? <p>{id ? "Tidak ada saran biaya atau bunga." : "No charge or interest suggested."}</p> : null}
            </>
          )}
        </div>
      )}
    </div>
  );
}
