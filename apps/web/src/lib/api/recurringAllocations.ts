import createClient from "openapi-fetch";
import type { components, paths } from "@/lib/api/schema";
import { ensureCsrfToken } from "@/lib/api/client";

const typedClient = createClient<paths>({ baseUrl: "", credentials: "include" });

async function csrfHeader(): Promise<Record<string, string>> {
  return { "X-CSRF-Token": await ensureCsrfToken() };
}

async function unwrap<T>(req: Promise<{ response: Response; error?: unknown; data?: T }>): Promise<T> {
  const res = await req;
  if (!res.response.ok) {
    const err = res.error as { detail?: string; title?: string } | undefined;
    throw new Error(err?.detail ?? err?.title ?? `Request failed (${res.response.status})`);
  }
  return res.data!;
}

export type StatisticalAccountDto = components["schemas"]["StatisticalAccount"];
export type RecurringJournalTemplateDto = components["schemas"]["RecurringJournalTemplate"];
export type AllocationScheduleDto = components["schemas"]["AllocationSchedule"];

export function recurringAllocationsApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  const base = "/api/workspaces/{tenantId}/entities/{entityId}/finance" as const;
  return {
    listStatAccounts: () => unwrap(typedClient.GET(`${base}/statistical-accounts`, { params: { path }, cache: "no-store" })),
    listRecurringTemplates: () => unwrap(typedClient.GET(`${base}/recurring-templates`, { params: { path }, cache: "no-store" })),
    runRecurringTemplate: async (templateId: string, periodId: string, postingDate: string) =>
      unwrap(typedClient.POST(`${base}/recurring-templates/{templateId}/run`, {
        params: { path: { ...path, templateId } },
        headers: await csrfHeader(),
        body: { periodId, postingDate },
      })),
    listAllocations: () => unwrap(typedClient.GET(`${base}/allocations`, { params: { path }, cache: "no-store" })),
    runAllocation: async (scheduleId: string, periodId: string, postingDate: string) =>
      unwrap(typedClient.POST(`${base}/allocations/{scheduleId}/run`, {
        params: { path: { ...path, scheduleId } },
        headers: await csrfHeader(),
        body: { periodId, postingDate },
      })),
  };
}
