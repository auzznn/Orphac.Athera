"use client";

import { useEffect, useMemo, useState } from "react";
import {
  recurringAllocationsApi,
  type AllocationScheduleDto,
  type RecurringJournalTemplateDto,
  type StatisticalAccountDto,
} from "@/lib/api/recurringAllocations";
import { useLocale } from "@/lib/i18n/LocaleProvider";

const btn = "min-h-8 rounded-sm border border-control bg-surface px-2.5 text-xs font-semibold text-ink hover:bg-canvas disabled:opacity-50";

export function RecurringAllocationsPanel({
  tenantId,
  entityId,
  defaultPeriodId,
}: {
  tenantId: string;
  entityId: string;
  defaultPeriodId?: string;
}) {
  const { locale } = useLocale();
  const tr = (id: string, en: string) => (locale === "id-ID" ? id : en);
  const api = useMemo(() => recurringAllocationsApi(tenantId, entityId), [tenantId, entityId]);
  const [templates, setTemplates] = useState<RecurringJournalTemplateDto[]>([]);
  const [allocations, setAllocations] = useState<AllocationScheduleDto[]>([]);
  const [stats, setStats] = useState<StatisticalAccountDto[]>([]);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    Promise.all([api.listRecurringTemplates(), api.listAllocations(), api.listStatAccounts()])
      .then(([t, a, s]) => { if (active) { setTemplates(t); setAllocations(a); setStats(s); } })
      .catch(() => { /* optional summary */ });
    return () => { active = false; };
  }, [api]);

  if (templates.length === 0 && allocations.length === 0 && stats.length === 0 && !error && !message) return null;
  const today = new Date().toISOString().slice(0, 10);

  return (
    <section className="overflow-hidden rounded-md border border-hairline bg-surface">
      <div className="border-b border-hairline bg-canvas px-4 py-2.5">
        <h2 className="text-xs font-semibold text-ink">{tr("Jurnal Berulang, Alokasi & Akun Statistik (S26)", "Recurring Journals, Allocations & Statistical Accounts (S26)")}</h2>
      </div>
      <div className="space-y-3 p-4 text-xs">
        {error && <p role="alert" className="text-danger">{error}</p>}
        {message && <p role="status" className="text-ok">{message}</p>}
        {templates.length > 0 && (
          <div>
            <p className="mb-1 font-semibold text-pebble">{tr("Template Jurnal Berulang (melalui persetujuan 4 mata S19)", "Recurring Templates (routed via S19 four-eyes approval)")}</p>
            <ul className="space-y-1">
              {templates.map((t) => (
                <li key={t.templateId} className="flex items-center justify-between gap-2 font-code">
                  <span>{t.code} · {t.name} ({t.cadence})</span>
                  {defaultPeriodId && t.templateId && (
                    <button type="button" className={btn} onClick={() => {
                      setError(""); setMessage("");
                      api.runRecurringTemplate(t.templateId!, defaultPeriodId, today)
                        .then(() => setMessage(tr("Permintaan jurnal berulang diajukan.", "Recurring journal request submitted.")))
                        .catch((e) => setError((e as Error).message));
                    }}>{tr("Jalankan", "Run")}</button>
                  )}
                </li>
              ))}
            </ul>
          </div>
        )}
        {allocations.length > 0 && (
          <div className="border-t border-hairline pt-2">
            <p className="mb-1 font-semibold text-pebble">{tr("Jadwal Alokasi", "Allocation Schedules")}</p>
            <ul className="space-y-1">
              {allocations.map((a) => (
                <li key={a.scheduleId} className="flex items-center justify-between gap-2 font-code">
                  <span>{a.code} · {a.name} ({a.weightMode})</span>
                  {defaultPeriodId && a.scheduleId && (
                    <button type="button" className={btn} onClick={() => {
                      setError(""); setMessage("");
                      api.runAllocation(a.scheduleId!, defaultPeriodId, today)
                        .then(() => setMessage(tr("Permintaan jurnal alokasi diajukan.", "Allocation journal request submitted.")))
                        .catch((e) => setError((e as Error).message));
                    }}>{tr("Jalankan", "Run")}</button>
                  )}
                </li>
              ))}
            </ul>
          </div>
        )}
        {stats.length > 0 && (
          <div className="border-t border-hairline pt-2">
            <p className="mb-1 font-semibold text-pebble">{tr("Akun Statistik (di luar Neraca Saldo)", "Statistical Accounts (excluded from Trial Balance)")}</p>
            <p className="font-code">{stats.map((s) => `${s.code} (${s.unitLabel})`).join(" · ")}</p>
          </div>
        )}
      </div>
    </section>
  );
}
