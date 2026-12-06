"use client";

import { useEffect, useMemo, useState } from "react";
import { dimensionsApi, type ApiProblemError, type DimensionsOverviewResponse } from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const btn = "min-h-9 rounded-sm border border-control bg-surface px-3 text-xs font-semibold text-ink hover:bg-hover disabled:opacity-50";
const input = "block min-h-9 w-full rounded-sm border border-control bg-surface px-2.5 text-sm text-ink";

export function DimensionsPanel({ tenantId, entityId }: { tenantId: string; entityId: string }) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => (locale === "id-ID" ? id : en);
  const api = useMemo(() => dimensionsApi(tenantId, entityId), [tenantId, entityId]);
  const [data, setData] = useState<DimensionsOverviewResponse | null>(null);
  const [type, setType] = useState("DEPARTMENT");
  const [code, setCode] = useState("");
  const [name, setName] = useState("");
  const [scope, setScope] = useState("ALL_ENTITIES");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [rev, setRev] = useState(0);

  useEffect(() => {
    let active = true;
    api.list()
      .then((res) => { if (active) { setData(res); setError(""); } })
      .catch((e) => { if (active) setError((e as ApiProblemError).detail ?? (e as Error).message); });
    return () => { active = false; };
  }, [api, rev]);

  async function run(fn: () => Promise<unknown>) {
    setBusy(true);
    setError("");
    try { await fn(); setRev((r) => r + 1); }
    catch (e) { setError((e as ApiProblemError).detail ?? (e as Error).message); }
    finally { setBusy(false); }
  }

  return (
    <section id="finance-dimensions" className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-hairline bg-hover px-4 py-2.5">
        <div>
          <h2 className="text-xs font-semibold text-ink">{tr("Dimensi akuntansi (departemen, cabang, proyek)","Accounting dimensions (department, branch, project)")}</h2>
          <p className="mt-0.5 text-xs text-pebble">{tr("Dimensi tenant dengan kelayakan perusahaan dan aturan wajib departemen pada akun laba rugi (OD-17).","Tenant dimensions with company eligibility and mandatory department policy on P&L lines (OD-17).")}</p>
        </div>
        {data && (
          <label className="inline-flex items-center gap-2 text-xs font-medium text-ink">
            <input
              type="checkbox"
              checked={data.requireDepartmentOnPnl}
              disabled={!data.canManage || busy}
              onChange={(e) => void run(() => api.setPolicy(e.target.checked))}
            />
            <span>{tr("Wajibkan departemen pada laba rugi","Require department on P&L")}</span>
          </label>
        )}
      </div>

      <div className="space-y-4 p-4">
        {error && <p role="alert" className="text-xs text-danger">{error}</p>}

        {data?.canManage && (
          <form
            className="grid gap-3 sm:grid-cols-5"
            onSubmit={(e) => {
              e.preventDefault();
              void run(async () => {
                await api.create({ dimensionType: type, code, name, entityScope: scope, isEligibleForCurrentEntity: true });
                setCode("");
                setName("");
              });
            }}
          >
            <div className="space-y-1">
              <label htmlFor="dim-type" className="block text-xs text-pebble">{tr("Jenis", "Type")}</label>
              <select id="dim-type" className={input} value={type} onChange={(e) => setType(e.target.value)}>
                <option value="DEPARTMENT">{tr("Departemen", "Department")}</option>
                <option value="BRANCH">{tr("Cabang", "Branch")}</option>
                <option value="PROJECT">{tr("Proyek", "Project")}</option>
              </select>
            </div>
            <div className="space-y-1">
              <label htmlFor="dim-code" className="block text-xs text-pebble">{tr("Kode", "Code")}</label>
              <input id="dim-code" className={input} value={code} onChange={(e) => setCode(e.target.value)} required maxLength={32} placeholder="SALES" />
            </div>
            <div className="space-y-1">
              <label htmlFor="dim-name" className="block text-xs text-pebble">{tr("Nama", "Name")}</label>
              <input id="dim-name" className={input} value={name} onChange={(e) => setName(e.target.value)} required maxLength={120} placeholder="Sales & Marketing" />
            </div>
            <div className="space-y-1">
              <label htmlFor="dim-scope" className="block text-xs text-pebble">{tr("Cakupan perusahaan","Company scope")}</label>
              <select id="dim-scope" className={input} value={scope} onChange={(e) => setScope(e.target.value)}>
                <option value="ALL_ENTITIES">{tr("Semua perusahaan","All companies")}</option>
                <option value="SELECTED_ENTITIES">{tr("Perusahaan terpilih","Selected companies")}</option>
              </select>
            </div>
            <div className="flex items-end">
              <button type="submit" className={btn + " w-full"} disabled={busy || !code.trim() || !name.trim()}>
                {tr("Tambah dimensi","Add dimension")}
              </button>
            </div>
          </form>
        )}

        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead>
              <tr className="border-b border-hairline text-pebble">
                <th className="py-2 pr-3">{tr("Jenis", "Type")}</th>
                <th className="py-2 pr-3">{tr("Kode", "Code")}</th>
                <th className="py-2 pr-3">{tr("Nama", "Name")}</th>
                <th className="py-2 pr-3">{tr("Status", "Status")}</th>
                <th className="py-2 pr-3">{tr("Kelayakan perusahaan ini","Eligible here")}</th>
                {data?.canManage && <th className="py-2 text-right">{tr("Aksi", "Action")}</th>}
              </tr>
            </thead>
            <tbody className="divide-y divide-hairline">
              {!data || data.items.length === 0 ? (
                <tr><td colSpan={data?.canManage ? 6 : 5} className="py-3 text-pebble">{tr("Belum ada dimensi terdaftar.", "No dimensions configured yet.")}</td></tr>
              ) : (
                data.items.map((item) => (
                  <tr key={item.dimensionValueId}>
                    <td className="py-2 pr-3 font-code">{item.dimensionType}</td>
                    <td className="py-2 pr-3 font-code font-semibold">{item.code}</td>
                    <td className="py-2 pr-3">{item.name}</td>
                    <td className="py-2 pr-3">{item.status}</td>
                    <td className="py-2 pr-3">{item.isEligibleForCurrentEntity ? tr("Ya", "Yes") : tr("Tidak", "No")}</td>
                    {data.canManage && (
                      <td className="py-2 text-right space-x-2">
                        <button
                          type="button"
                          className={btn}
                          disabled={busy}
                          onClick={() => void run(() => api.update(item.dimensionValueId, {
                            name: item.name,
                            entityScope: item.entityScope,
                            status: item.status === "ACTIVE" ? "INACTIVE" : "ACTIVE",
                            isEligibleForCurrentEntity: item.isEligibleForCurrentEntity,
                          }))}
                        >
                          {item.status === "ACTIVE" ? tr("Nonaktifkan", "Deactivate") : tr("Aktifkan", "Activate")}
                        </button>
                      </td>
                    )}
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>
    </section>
  );
}
