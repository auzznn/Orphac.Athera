import createClient from "openapi-fetch";
import { ensureCsrfToken } from "@/lib/api/client";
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

export type FxRevaluationPreviewDto = components["schemas"]["FxRevaluationPreview"];
export type FxRevaluationRunDto = components["schemas"]["FxRevaluationRunDto"];

export function fxRevaluationApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  const csrfHeaders = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });

  return {
    preview: (periodId: string) =>
      unwrap(typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/fx-revaluation/preview", {
        params: { path, query: { periodId } },
        cache: "no-store",
      })),
    run: async (periodId: string, idempotencyKey?: string) =>
      unwrap(typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/fx-revaluation/run", {
        params: { path },
        headers: await csrfHeaders(),
        body: { periodId, idempotencyKey },
      })),
    listRuns: (periodId?: string) =>
      unwrap(typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/fx-revaluation/runs", {
        params: { path, query: periodId ? { periodId } : undefined },
        cache: "no-store",
      })),
  };
}
