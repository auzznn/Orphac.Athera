"use client";

import { useEffect, useMemo, useState } from "react";
import {
  inventoryOperationsApi,
  type InventoryAdjustmentDto,
  type InventoryTransferOrderDto,
  type StockCountDto,
} from "@/lib/api/inventoryOps";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatIdr } from "@/lib/i18n/messages";

const btn = "min-h-8 rounded-sm border border-control bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50";

export function InventoryOperationsPanel({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => (locale === "id-ID" ? id : en);
  const api = useMemo(() => inventoryOperationsApi(tenantId, entityId), [tenantId, entityId]);
  const [adjustments, setAdjustments] = useState<InventoryAdjustmentDto[]>([]);
  const [counts, setCounts] = useState<StockCountDto[]>([]);
  const [transfers, setTransfers] = useState<InventoryTransferOrderDto[]>([]);
  const [error, setError] = useState("");
  const [rev, setRev] = useState(0);

  useEffect(() => {
    let active = true;
    Promise.all([api.listAdjustments(), api.listCounts(), api.listTransferOrders()])
      .then(([a, c, t]) => { if (active) { setAdjustments(a); setCounts(c); setTransfers(t); } })
      .catch(() => { /* optional summary */ });
    return () => { active = false; };
  }, [api, rev]);

  if (adjustments.length === 0 && counts.length === 0 && transfers.length === 0 && !error) return null;

  const today = new Date().toISOString().slice(0, 10);

  return (
    <section className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="border-b border-hairline bg-canvas px-4 py-2.5">
        <h2 className="text-xs font-semibold text-ink">{tr("Penyesuaian, Stock Opname & Transfer Antar-Gudang (S25)", "Adjustments, Stock Counts & In-Transit Transfers (S25)")}</h2>
      </div>
      <div className="space-y-3 p-4 text-xs">
        {error && <p role="alert" className="text-danger">{error}</p>}
        {adjustments.length > 0 && (
          <div>
            <p className="mb-1 font-semibold text-pebble">{tr("Penyesuaian Persediaan", "Inventory Adjustments")}</p>
            <ul className="space-y-1">
              {adjustments.map((a) => (
                <li key={a.adjustmentId} className="flex items-center justify-between gap-2 font-code">
                  <span>{a.adjustmentNumber} · {a.adjustmentKind} · ΔQty {String(a.quantityDelta)}</span>
                  <span className="flex items-center gap-2">
                    {formatIdr(Number(a.valueDelta))} · {a.status}
                    {a.status === "SUBMITTED" && a.adjustmentId && (
                      <button type="button" className={btn} onClick={() => {
                        setError("");
                        api.approveAdjustment(a.adjustmentId!).then(() => setRev((r) => r + 1)).catch((e) => setError((e as Error).message));
                      }}>{tr("Setujui", "Approve")}</button>
                    )}
                  </span>
                </li>
              ))}
            </ul>
          </div>
        )}
        {counts.length > 0 && (
          <div className="border-t border-hairline pt-2">
            <p className="mb-1 font-semibold text-pebble">{tr("Stock Opname", "Stock Counts")}</p>
            <ul className="space-y-1">
              {counts.map((c) => (
                <li key={c.stockCountId} className="flex items-center justify-between gap-2 font-code">
                  <span>{c.countNumber} · Δ {String(c.varianceQuantity)}</span>
                  <span className="flex items-center gap-2">
                    {c.status}
                    {c.status === "SUBMITTED" && c.stockCountId && (
                      <button type="button" className={btn} onClick={() => {
                        setError("");
                        api.approveCount(c.stockCountId!).then(() => setRev((r) => r + 1)).catch((e) => setError((e as Error).message));
                      }}>{tr("Setujui", "Approve")}</button>
                    )}
                  </span>
                </li>
              ))}
            </ul>
          </div>
        )}
        {transfers.length > 0 && (
          <div className="border-t border-hairline pt-2">
            <p className="mb-1 font-semibold text-pebble">{tr("Transfer Antar-Gudang (In-Transit)", "Inter-Warehouse Transfer Orders")}</p>
            <ul className="space-y-1">
              {transfers.map((t) => (
                <li key={t.transferOrderId} className="flex items-center justify-between gap-2 font-code">
                  <span>{t.transferNumber} · Qty {String(t.quantity)}</span>
                  <span className="flex items-center gap-2">
                    {formatIdr(Number(t.dispatchedCarryingAmount))} · {t.status}
                    {t.status === "SUBMITTED" && t.transferOrderId && (
                      <button type="button" className={btn} onClick={() => {
                        setError("");
                        api.dispatchTransferOrder(t.transferOrderId!).then(() => setRev((r) => r + 1)).catch((e) => setError((e as Error).message));
                      }}>{tr("Kirim", "Dispatch")}</button>
                    )}
                    {t.status === "DISPATCHED" && t.transferOrderId && (
                      <button type="button" className={btn} onClick={() => {
                        setError("");
                        api.receiveTransferOrder(t.transferOrderId!, today).then(() => setRev((r) => r + 1)).catch((e) => setError((e as Error).message));
                      }}>{tr("Terima", "Receive")}</button>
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
