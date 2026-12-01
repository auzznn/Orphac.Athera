"use client";

import { useEffect, useMemo, useState } from "react";
import { apArCompletenessApi, type ApiProblemError } from "@/lib/api/client";
import type { components } from "@/lib/api/schema";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatIdr } from "@/lib/i18n/messages";

type SupplierAdvance = components["schemas"]["SupplierAdvance"];
type RefundReceivable = components["schemas"]["SupplierRefundReceivable"];
type CustomerAdvance = components["schemas"]["CustomerAdvance"];
type ReceivableWriteOff = components["schemas"]["ReceivableWriteOff"];

const btn = "min-h-8 rounded-sm border border-control bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50";

export function ApCompletenessPanel({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => (locale === "id-ID" ? id : en);
  const api = useMemo(() => apArCompletenessApi(tenantId, entityId), [tenantId, entityId]);
  const [advances, setAdvances] = useState<SupplierAdvance[]>([]);
  const [refunds, setRefunds] = useState<RefundReceivable[]>([]);
  const [error, setError] = useState("");
  const [rev, setRev] = useState(0);

  useEffect(() => {
    let active = true;
    Promise.all([api.listSupplierAdvances(), api.listRefundReceivables()])
      .then(([a, r]) => { if (active) { setAdvances(a); setRefunds(r); } })
      .catch(() => { /* optional summary */ });
    return () => { active = false; };
  }, [api, rev]);

  if (advances.length === 0 && refunds.length === 0 && !error) return null;

  return (
    <section className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="border-b border-hairline bg-canvas px-4 py-2.5">
        <h2 className="text-xs font-semibold text-ink">{tr("Uang Muka & Piutang Pengembalian Pemasok (OD-05/OD-08)", "Supplier Advances & Post-Payment Refund Receivables (OD-05/OD-08)")}</h2>
      </div>
      <div className="space-y-3 p-4 text-xs">
        {error && <p role="alert" className="text-danger">{error}</p>}
        {advances.length > 0 && (
          <div className="overflow-x-auto">
            <table className="w-full tabular-nums">
              <thead><tr className="border-b border-hairline text-left text-pebble">
                <th className="py-1.5 pr-3">{tr("Nomor", "Number")}</th>
                <th className="py-1.5 pr-3">{tr("Referensi", "Reference")}</th>
                <th className="py-1.5 pr-3 text-right">{tr("Sisa", "Remaining")}</th>
                <th className="py-1.5 pr-3">Status</th>
                <th className="py-1.5 text-right">{tr("Aksi", "Action")}</th>
              </tr></thead>
              <tbody className="divide-y divide-hairline">
                {advances.map((a) => (
                  <tr key={a.advanceId}>
                    <td className="py-1.5 pr-3 font-code">{a.advanceNumber}</td>
                    <td className="py-1.5 pr-3">{a.reference}</td>
                    <td className="py-1.5 pr-3 text-right font-code">{formatIdr(Number(a.remainingAmount))}</td>
                    <td className="py-1.5 pr-3">{a.status}</td>
                    <td className="py-1.5 text-right">
                      {a.status === "SUBMITTED" && a.advanceId && (
                        <button type="button" className={btn} onClick={() => {
                          setError("");
                          api.approveSupplierAdvance(a.advanceId!).then(() => setRev((r) => r + 1)).catch((e) => setError((e as ApiProblemError).detail ?? (e as Error).message));
                        }}>{tr("Setujui", "Approve")}</button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {refunds.length > 0 && (
          <div className="border-t border-hairline pt-2">
            <p className="mb-1 font-semibold text-pebble">{tr("Piutang Pengembalian Pemasok", "Supplier Refund Receivables")}</p>
            <ul className="space-y-1">
              {refunds.map((r) => (
                <li key={r.refundReceivableId} className="flex justify-between font-code">
                  <span>{r.referenceNumber} · {r.reason}</span>
                  <span>{formatIdr(Number(r.amount))} · {r.status}</span>
                </li>
              ))}
            </ul>
          </div>
        )}
      </div>
    </section>
  );
}

export function ArCompletenessPanel({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => (locale === "id-ID" ? id : en);
  const api = useMemo(() => apArCompletenessApi(tenantId, entityId), [tenantId, entityId]);
  const [advances, setAdvances] = useState<CustomerAdvance[]>([]);
  const [writeOffs, setWriteOffs] = useState<ReceivableWriteOff[]>([]);
  const [error, setError] = useState("");
  const [rev, setRev] = useState(0);

  useEffect(() => {
    let active = true;
    Promise.all([api.listCustomerAdvances(), api.listWriteOffs()])
      .then(([a, w]) => { if (active) { setAdvances(a); setWriteOffs(w); } })
      .catch(() => { /* optional summary */ });
    return () => { active = false; };
  }, [api, rev]);

  if (advances.length === 0 && writeOffs.length === 0 && !error) return null;

  return (
    <section className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="border-b border-hairline bg-canvas px-4 py-2.5">
        <h2 className="text-xs font-semibold text-ink">{tr("Uang Muka Pelanggan & Penghapusan Piutang (OD-09)", "Customer Advances & Receivable Write-Offs (OD-09)")}</h2>
      </div>
      <div className="space-y-3 p-4 text-xs">
        {error && <p role="alert" className="text-danger">{error}</p>}
        {advances.length > 0 && (
          <div className="overflow-x-auto">
            <table className="w-full tabular-nums">
              <thead><tr className="border-b border-hairline text-left text-pebble">
                <th className="py-1.5 pr-3">{tr("Nomor", "Number")}</th>
                <th className="py-1.5 pr-3">{tr("Referensi", "Reference")}</th>
                <th className="py-1.5 pr-3 text-right">{tr("Sisa", "Remaining")}</th>
                <th className="py-1.5 pr-3">Status</th>
                <th className="py-1.5 text-right">{tr("Aksi", "Action")}</th>
              </tr></thead>
              <tbody className="divide-y divide-hairline">
                {advances.map((a) => (
                  <tr key={a.advanceId}>
                    <td className="py-1.5 pr-3 font-code">{a.advanceNumber}</td>
                    <td className="py-1.5 pr-3">{a.reference}</td>
                    <td className="py-1.5 pr-3 text-right font-code">{formatIdr(Number(a.remainingAmount))}</td>
                    <td className="py-1.5 pr-3">{a.status}</td>
                    <td className="py-1.5 text-right">
                      {a.status === "SUBMITTED" && a.advanceId && (
                        <button type="button" className={btn} onClick={() => {
                          setError("");
                          api.approveCustomerAdvance(a.advanceId!).then(() => setRev((r) => r + 1)).catch((e) => setError((e as ApiProblemError).detail ?? (e as Error).message));
                        }}>{tr("Setujui", "Approve")}</button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {writeOffs.length > 0 && (
          <div className="border-t border-hairline pt-2">
            <p className="mb-1 font-semibold text-pebble">{tr("Penghapusan Piutang", "Receivable Write-Offs")}</p>
            <ul className="space-y-1">
              {writeOffs.map((w) => (
                <li key={w.writeOffId} className="flex items-center justify-between gap-2 font-code">
                  <span>{w.writeOffNumber} · {w.reason}</span>
                  <span className="flex items-center gap-2">
                    {formatIdr(Number(w.amount))} · {w.status}
                    {w.status === "SUBMITTED" && w.writeOffId && (
                      <button type="button" className={btn} onClick={() => {
                        setError("");
                        api.approveWriteOff(w.writeOffId!).then(() => setRev((r) => r + 1)).catch((e) => setError((e as ApiProblemError).detail ?? (e as Error).message));
                      }}>{tr("Setujui", "Approve")}</button>
                    )}
                  </span>
                </li>
              ))}
            </ul>
          </div>
        )}
      </div>
    </section>
  );
}
