"use client";

import { useEffect, useMemo, useState } from "react";
import { fxRevaluationApi, type FxRevaluationPreviewDto, type FxRevaluationRunDto } from "@/lib/api/fx-revaluation";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatIdr } from "@/lib/i18n/messages";

const btn = "min-h-9 rounded-sm border border-control bg-surface px-3 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50";

export function FxRevaluationPanel({
  tenantId,
  entityId,
  periodId,
  canRun,
}: {
  tenantId: string;
  entityId: string;
  periodId?: string;
  canRun?: boolean;
}) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => (locale === "id-ID" ? id : en);
  const api = useMemo(() => fxRevaluationApi(tenantId, entityId), [tenantId, entityId]);

  const [preview, setPreview] = useState<FxRevaluationPreviewDto | null>(null);
  const [runs, setRuns] = useState<FxRevaluationRunDto[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [rev, setRev] = useState(0);

  useEffect(() => {
    if (!periodId) return;
    let active = true;
    Promise.all([api.preview(periodId), api.listRuns(periodId)])
      .then(([p, r]) => { if (active) { setPreview(p); setRuns(r); setError(""); } })
      .catch((e) => { if (active) setError((e as Error).message); });
    return () => { active = false; };
  }, [api, periodId, rev]);

  if (!periodId) return null;

  return (
    <section id="reports-fx-revaluation" className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
        <div>
          <h2 className="text-xs font-semibold text-ink">
            {tr("Revaluasi Kurs Akhir Periode (OD-18 / IAS 21)", "Period-End FX Revaluation (OD-18 / IAS 21)")}
          </h2>
          <p className="mt-0.5 text-xs text-pebble">
            {tr("Menilai ulang pos moneter valas terbuka (AR, AP, kas/bank valas) pada kurs penutupan dengan pembalikan otomatis hari ke-1 periode berikutnya.", "Revalues open foreign-currency monetary items (AR, AP, FX cash/bank) at closing rate with automatic Day 1 next-period reversal.")}
          </p>
        </div>
        {preview && canRun && (
          <button
            type="button"
            className={btn}
            disabled={busy || !preview.canRun || (preview.lines?.length ?? 0) === 0}
            onClick={() => {
              setBusy(true);
              setError("");
              api.run(periodId)
                .then(() => setRev((r) => r + 1))
                .catch((e) => setError((e as Error).message))
                .finally(() => setBusy(false));
            }}
          >
            {tr("Jalankan Revaluasi Kurs", "Run FX Revaluation")}
          </button>
        )}
      </div>

      <div className="space-y-4 p-4 text-xs">
        {error && <p role="alert" className="text-danger">{error}</p>}

        {preview && (preview.blockers?.length ?? 0) > 0 && (
          <ul className="list-disc space-y-1 pl-5 text-danger">
            {preview.blockers.map((b, i) => <li key={i}>{b}</li>)}
          </ul>
        )}

        {preview && (preview.lines?.length ?? 0) === 0 && (
          <p className="text-pebble">
            {tr("Tidak ada pos moneter valas terbuka pada periode ini (tidak berlaku).", "No open foreign-currency monetary balances in this period (not applicable).")}
          </p>
        )}

        {preview && (preview.lines?.length ?? 0) > 0 && (
          <>
            <div className="grid gap-3 sm:grid-cols-3">
              <div className="rounded-sm border border-hairline bg-canvas p-2.5">
                <div className="text-pebble">{tr("Laba Belum Terealisasi", "Unrealized FX Gain")}</div>
                <div className="mt-1 font-mono font-semibold tabular-nums text-ink">{formatIdr(Number(preview.totalUnrealizedGain))}</div>
              </div>
              <div className="rounded-sm border border-hairline bg-canvas p-2.5">
                <div className="text-pebble">{tr("Rugi Belum Terealisasi", "Unrealized FX Loss")}</div>
                <div className="mt-1 font-mono font-semibold tabular-nums text-ink">{formatIdr(Number(preview.totalUnrealizedLoss))}</div>
              </div>
              <div className="rounded-sm border border-hairline bg-canvas p-2.5">
                <div className="text-pebble">{tr("Selisih Neto", "Net Unrealized")}</div>
                <div className="mt-1 font-mono font-semibold tabular-nums text-ink">{formatIdr(Number(preview.netUnrealizedAmount))}</div>
              </div>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left tabular-nums">
                <thead>
                  <tr className="border-b border-hairline text-pebble">
                    <th className="py-1.5 pr-3">{tr("Kategori", "Category")}</th>
                    <th className="py-1.5 pr-3">{tr("Referensi", "Reference")}</th>
                    <th className="py-1.5 pr-3">{tr("Valas", "CCY")}</th>
                    <th className="py-1.5 pr-3 text-right">{tr("Saldo Valas", "Foreign Open")}</th>
                    <th className="py-1.5 pr-3 text-right">{tr("Kurs Tutup", "Closing Rate")}</th>
                    <th className="py-1.5 pr-3 text-right">{tr("Historis", "Historical")}</th>
                    <th className="py-1.5 pr-3 text-right">{tr("Revaluasi", "Revalued")}</th>
                    <th className="py-1.5 text-right">{tr("Laba/(Rugi)", "Gain/(Loss)")}</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {preview.lines.map((l, idx) => (
                    <tr key={`${l.itemCategory}-${l.sourceReference}-${idx}`}>
                      <td className="py-1.5 pr-3 text-pebble">{l.itemCategory}</td>
                      <td className="py-1.5 pr-3 font-mono text-ink">{l.sourceReference}</td>
                      <td className="py-1.5 pr-3 font-mono font-semibold text-ink">{l.currencyCode}</td>
                      <td className="py-1.5 pr-3 text-right font-mono">{Number(l.foreignOpenAmount).toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</td>
                      <td className="py-1.5 pr-3 text-right font-mono">{l.closingRate != null ? Number(l.closingRate).toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 4 }) : "—"}</td>
                      <td className="py-1.5 pr-3 text-right font-mono">{formatIdr(Number(l.historicalFunctionalAmount))}</td>
                      <td className="py-1.5 pr-3 text-right font-mono">{formatIdr(Number(l.revaluedFunctionalAmount))}</td>
                      <td className="py-1.5 text-right font-mono font-semibold text-ink">{formatIdr(Number(l.unrealizedGainLoss))}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}

        {runs.length > 0 && (
          <div className="border-t border-hairline pt-3">
            <h3 className="mb-2 text-xs font-semibold text-ink">{tr("Riwayat Revaluasi Periode", "Period Revaluation Runs")}</h3>
            <ul className="space-y-1 font-mono text-xs text-pebble">
              {runs.map((r) => (
                <li key={r.runId} className="flex flex-wrap justify-between gap-2">
                  <span>{r.revaluationDate} (Rev {r.reversalDate}) · Cycle {r.closeCycle} · <strong>{r.status}</strong></span>
                  <span>Net {formatIdr(Number(r.netUnrealizedAmount))}</span>
                </li>
              ))}
            </ul>
          </div>
        )}
      </div>
    </section>
  );
}
