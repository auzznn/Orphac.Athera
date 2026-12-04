import createClient from "openapi-fetch";
import type { components, paths } from "@/lib/api/schema";
import { ensureCsrfToken, extractProblemError } from "@/lib/api/client";

const typedClient = createClient<paths>({ baseUrl: "", credentials: "include" });

export type AssistantStatusResponse = components["schemas"]["AssistantStatusResponse"];
export type AssistantRunResponse = components["schemas"]["AssistantRunResponse"];
export type AssistantThreadResponse = components["schemas"]["AssistantThreadResponse"];
export type AssistantThreadTurnDto = components["schemas"]["AssistantThreadTurnDto"];
export type AssistantCitationDto = components["schemas"]["AssistantCitationDto"];
export type AssistantRecordContextDto = components["schemas"]["AssistantRecordContextDto"];

async function unwrap<T>(req: Promise<{ response: Response; error?: unknown; data?: T }>): Promise<T> {
  const res = await req;
  if (!res.response.ok) {
    throw extractProblemError(res.error, res.response.status);
  }
  return res.data!;
}

export function assistantApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  return {
    status: () =>
      unwrap(
        typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/assistant/status", {
          params: { path },
          cache: "no-store",
        }),
      ),
    startRun: async (input: {
      threadId?: string | null;
      message: string;
      locale: string;
      context?: AssistantRecordContextDto | null;
    }) => {
      const csrf = await ensureCsrfToken();
      return unwrap(
        typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/assistant/runs", {
          params: { path },
          headers: { "X-CSRF-Token": csrf },
          body: {
            threadId: input.threadId ?? null,
            message: input.message,
            locale: input.locale,
            context: input.context ?? null,
          },
        }),
      );
    },
    thread: (threadId: string) =>
      unwrap(
        typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/assistant/threads/{threadId}", {
          params: { path: { ...path, threadId } },
          cache: "no-store",
        }),
      ),
  };
}
