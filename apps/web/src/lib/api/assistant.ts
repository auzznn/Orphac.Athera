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
export type AssistantProposalSummaryDto = components["schemas"]["AssistantProposalSummaryDto"];
export type AssistantProposalDto = components["schemas"]["AssistantProposalDto"];
export type CreateSalesOrderRequest = components["schemas"]["CreateSalesOrderRequest"];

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
      attachmentId?: string | null;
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
            attachmentId: input.attachmentId ?? null,
          } as never,
        }),
      );
    },
    uploadAttachment: async (file: File) => {
      const csrf = await ensureCsrfToken();
      const buffer = await file.arrayBuffer();
      let binary = "";
      const bytes = new Uint8Array(buffer);
      for (let i = 0; i < bytes.length; i += 1) binary += String.fromCharCode(bytes[i]);
      const contentBase64 = btoa(binary);
      return unwrap(
        typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/assistant/attachments", {
          params: { path },
          headers: { "X-CSRF-Token": csrf },
          body: { fileName: file.name, contentType: "application/pdf", contentBase64 } as never,
        }),
      );
    },
    proposal: (proposalId: string) =>
      unwrap(
        typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/assistant/proposals/{proposalId}", {
          params: { path: { ...path, proposalId } },
          cache: "no-store",
        }),
      ),
    confirmProposal: async (proposalId: string, body: CreateSalesOrderRequest) => {
      const csrf = await ensureCsrfToken();
      return unwrap(
        typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/assistant/proposals/{proposalId}/confirm", {
          params: { path: { ...path, proposalId } },
          headers: { "X-CSRF-Token": csrf },
          body,
        }),
      );
    },
    dismissProposal: async (proposalId: string, reason?: string) => {
      const csrf = await ensureCsrfToken();
      return unwrap(
        typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/assistant/proposals/{proposalId}/dismiss", {
          params: { path: { ...path, proposalId } },
          headers: { "X-CSRF-Token": csrf },
          body: { reason: reason ?? null } as never,
        }),
      );
    },
    attachmentContentUrl: (attachmentId: string) =>
      `/api/workspaces/${tenantId}/entities/${entityId}/assistant/attachments/${attachmentId}/content`,
    thread: (threadId: string) =>
      unwrap(
        typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/assistant/threads/{threadId}", {
          params: { path: { ...path, threadId } },
          cache: "no-store",
        }),
      ),
  };
}
