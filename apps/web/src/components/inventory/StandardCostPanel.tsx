"use client";

import { useEffect, useMemo, useState } from "react";
import { dimensionsApi, inventoryCostingApi, type ApiProblemError, type DimensionValueDto, type StandardCostListRowDto } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const field = "mt-1 min-h-9 w-full rounded-sm border border-control bg-surface px-2 text-sm";
const button = "min-h-9 rounded-sm border border-control bg-surface px-3 text-xs font-semibold hover:bg-canvas disabled:opacity-50";

export function StandardCostPanel({
  tenantId, entityId, itemId, unit, currency, canPrepare, canApprove,
}: {
  tenantId: string;
  entityId: string;
  itemId?: string;
  unit?: string;
  currency: string;
  canPrepare: boolean;
  canApprove: boolean;
}) {
  const { locale } = useLocale();
  const label = (id: string, en: string) => locale === "id-ID" ? id : en;
  const api = useMemo(() => inventoryCostingApi(tenantId, entityId), [tenantId, entityId]);
  const [versions, setVersions] = useState<StandardCostListRowDto[] | null>(null);
  const [departments, setDepartments] = useState<DimensionValueDto[]>([]);
  const [departmentRequired, setDepartmentRequired] = useState(false);
  const [department, setDepartment] = useState("");
  const [effectiveFrom, setEffectiveFrom] = useState("");
  const [unitCost, setUnitCost] = useState("");
  const [evidenceReference, setEvidenceReference] = useState("");
  const [busy, setBusy] = useState(false);
  const [problem, setProblem] = useState("");

  useEffect(() => {
    let active = true;
    api.standardCosts(itemId).then((data) => { if (active) setVersions(data); })
      .catch((error: ApiProblemError) => { if (active) setProblem(error.detail); });
    if (canApprove) {
      dimensionsApi(tenantId, entityId).list().then((data) => {
        if (!active) return;
        setDepartments(data.items.filter((d) => d.dimensionType === "DEPARTMENT" && d.status === "ACTIVE" && d.isEligibleForCurrentEntity));
        setDepartmentRequired(data.requireDepartmentOnPnl);
      }).catch((error: ApiProblemError) => { if (active) setProblem(error.detail); });
    }
    return () => { active = false; };
  }, [api, itemId, canApprove, tenantId, entityId]);

  async function run(action: () => Promise<unknown>) {
    setBusy(true);
    setProblem("");
    try {
      await action();
      setVersions(await api.standardCosts(itemId));
    } catch (error) {
      setProblem((error as ApiProblemError).detail ?? (error as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="space-y-3 border-b border-hairline px-4 py-4 text-xs" aria-labelledby="standard-cost-versions">
      <h3 id="standard-cost-versions" className="font-semibold text-ink">{label("Versi biaya standar", "Standard cost versions")}</h3>
      {problem && <p role="alert" className="text-danger">{problem}</p>}
      {canPrepare && itemId && (
        <form className="grid items-end gap-2 sm:grid-cols-[auto_auto_1fr_auto]" onSubmit={(event) => {
          event.preventDefault();
          void run(async () => {
            await api.prepareStandardCost({ itemId, effectiveFrom, unitCost, evidenceReference: evidenceReference.trim() });
            setEffectiveFrom("");
            setUnitCost("");
            setEvidenceReference("");
          });
        }}>
          <label>{label("Tanggal berlaku", "Effective date")}<input className={field} type="date" required value={effectiveFrom} onChange={(e) => setEffectiveFrom(e.target.value)} /></label>
          <label>{label("Biaya standar", "Standard unit cost")} ({currency}/{unit})<input className={field} required inputMode="decimal" type="number" min="0.000001" step="0.000001" value={unitCost} onChange={(e) => setUnitCost(e.target.value)} /></label>
          <label>{label("Bukti dasar biaya", "Cost basis reference")}<input className={field} required maxLength={300} value={evidenceReference} onChange={(e) => setEvidenceReference(e.target.value)} /></label>
          <button className={button} disabled={busy} type="submit">{label("Siapkan versi", "Prepare version")}</button>
        </form>
      )}
      {canApprove && versions?.some((row) => row.version.status === "DRAFT") && (departmentRequired || departments.length > 0) && (
        <label className="block max-w-xs">{label("Departemen varians", "Variance department")}
          <select className={field} value={department} onChange={(event) => setDepartment(event.target.value)}>
            <option value="">{label("Pilih departemen", "Select department")}</option>
            {departments.map((d) => <option key={d.dimensionValueId} value={d.dimensionValueId}>{d.code} · {d.name}</option>)}
          </select>
        </label>
      )}
      {versions === null && !problem && <p role="status" className="text-pebble">{label("Memuat versi biaya…", "Loading cost versions…")}</p>}
      {versions?.length === 0 && <p className="text-pebble">{label("Belum ada versi biaya standar.", "No standard cost versions yet.")}</p>}
      {versions && versions.length > 0 && (
        <ul className="divide-y divide-hairline border-t border-hairline">
          {versions.map(({ version, itemCode, itemName, baseUomCode }) => (
            <li key={version.standardCostVersionId} className="flex flex-wrap items-center justify-between gap-2 py-2">
              <div className="min-w-0 break-words">
                {!itemId && <p className="font-semibold">{itemCode} · {itemName}</p>}
                <p className={itemId ? "font-semibold" : "text-pebble"}>{version.effectiveFrom} · {currency} {Number(version.standardUnitCost).toLocaleString(locale, { maximumFractionDigits: 6 })}/{unit ?? baseUomCode} · {version.status === "APPROVED" ? label("Disetujui", "Approved") : label("Draf", "Draft")}</p>
                <p className="text-pebble">{version.evidenceReference}</p>
              </div>
              {canApprove && version.status === "DRAFT" && (
                <button className={button} type="button" disabled={busy || (departmentRequired && !department)}
                  onClick={() => void run(() => api.approveStandardCost(version.standardCostVersionId, department || null))}>
                  {label("Setujui versi", "Approve version")}
                </button>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
