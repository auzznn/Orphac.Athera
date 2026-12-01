"use client";

import { useEffect, useMemo, useState } from "react";
import { budgetsApi, type BudgetVersionDto, type BudgetVsActualReportDto } from "@/lib/api/budgets";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { formatIdr } from "@/lib/i18n/messages";

export function BudgetVsActualPanel({
  tenantId,
  entityId,
  departmentId,
}: {
  tenantId: string;
  entityId: string;
  departmentId?: string;
}) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => (locale === "id-ID" ? id : en);
  const api = useMemo(() => budgetsApi(tenantId, entityId), [tenantId, entityId]);
  const [versions, setVersions] = useState<BudgetVersionDto[]>([]);
  const [selectedId, setSelectedId] = useState("");
  const [report, setReport] = useState<BudgetVsActualReportDto | null>(null);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    api.listVersions()
      .then((list) => {
        if (!active) return;
        setVersions(list);
        if (list.length > 0 && !selectedId && list[0].budgetVersionId) setSelectedId(list[0].budgetVersionId);
      })
      .catch(() => { /* optional summary */ });
    return () => { active = false; };
  }, [api, selectedId]);

  useEffect(() => {
    if (!selectedId) return;
    let active = true;
    api.getBudgetVsActual({ budgetVersionId: selectedId, departmentId: departmentId || undefined })
      .then((res) => { if (active) { setReport(res); setError(""); } })
      .catch((e) => { if (active) setError((e as Error).message); });
    return () => { active = false; };
  }, [api, selectedId, departmentId]);

  if (versions.length === 0 && !error) return null;

  return (
    <section className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-canvas px-4 py-2.5">
        <div>
          <h2 className="text-xs font-semibold text-ink">{tr("Anggaran vs Realisasi (Budget vs Actual)", "Budget vs. Actual")}</h2>
          <p className="text-xs text-pebble">{tr("Anggaran tidak pernah memposting ke buku besar.", "Budgets never post to the general ledger.")}</p>
        </div>
        <select
          aria-label={tr("Versi Anggaran", "Budget Version")}
          className="min-h-9 rounded-sm border border-control bg-surface px-2.5 text-xs text-ink"
          value={selectedId}
          onChange={(e) => setSelectedId(e.target.value)}
        >
          {versions.map((v) => (
            <option key={v.budgetVersionId} value={v.budgetVersionId}>
              {v.fiscalYear} · {v.code} · {v.name} ({v.status})
            </option>
          ))}
        </select>
      </div>
      <div className="space-y-3 p-4 text-xs">
        {error && <p role="alert" className="text-danger">{error}</p>}
        {report && (
          <div className="overflow-x-auto">
            <table className="w-full tabular-nums">
              <thead>
                <tr className="border-b border-hairline text-pebble">
                  <th className="py-1.5 text-left">{tr("Akun", "Account")}</th>
                  <th className="py-1.5 text-right">{tr("Anggaran", "Budget")}</th>
                  <th className="py-1.5 text-right">{tr("Realisasi", "Actual")}</th>
                  <th className="py-1.5 text-right">{tr("Varians", "Variance")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-hairline">
                {report.rows.map((r) => (
                  <tr key={r.accountId}>
                    <td className="py-1.5"><span className="font-code">{r.accountCode}</span> · {r.accountName}</td>
                    <td className="py-1.5 text-right font-code">{formatIdr(Number(r.budgetAmount))}</td>
                    <td className="py-1.5 text-right font-code">{formatIdr(Number(r.actualAmount))}</td>
                    <td className="py-1.5 text-right font-code font-semibold">{formatIdr(Number(r.favorableVariance))}</td>
                  </tr>
                ))}
              </tbody>
              <tfoot>
                <tr className="border-t-2 border-hairline font-semibold">
                  <td className="py-2">{tr("Laba Bersih", "Net Income")}</td>
                  <td className="py-2 text-right font-code">{formatIdr(Number(report.budgetNetIncome))}</td>
                  <td className="py-2 text-right font-code">{formatIdr(Number(report.actualNetIncome))}</td>
                  <td className="py-2 text-right font-code">{formatIdr(Number(report.netIncomeVariance))}</td>
                </tr>
              </tfoot>
            </table>
          </div>
        )}
      </div>
    </section>
  );
}
