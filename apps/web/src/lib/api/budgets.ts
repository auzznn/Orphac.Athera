import createClient from "openapi-fetch";
import type { components, paths } from "@/lib/api/schema";

const typedClient = createClient<paths>({ baseUrl: "", credentials: "include" });

async function unwrap<T>(req: Promise<{ response: Response; error?: unknown; data?: T }>): Promise<T> {
  const res = await req;
  if (!res.response.ok) {
    const err = res.error as { detail?: string; title?: string } | undefined;
    throw new Error(err?.detail ?? err?.title ?? `Request failed (${res.response.status})`);
  }
  return res.data!;
}

export type BudgetVersionDto = components["schemas"]["BudgetVersion"];
export type BudgetVsActualReportDto = components["schemas"]["BudgetVsActualReport"];

export function budgetsApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  return {
    listVersions: () =>
      unwrap(typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/budgets", { params: { path }, cache: "no-store" })),
    getBudgetVsActual: (query: {
      budgetVersionId: string;
      fromPeriodNumber?: number;
      toPeriodNumber?: number;
      departmentId?: string;
    }) =>
      unwrap(typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/reports/budget-vs-actual", {
        params: { path, query },
        cache: "no-store",
      })),
  };
}
