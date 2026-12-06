import createClient from "openapi-fetch";
import type { components, paths } from "@/lib/api/schema";
import { ensureCsrfToken, extractProblemError } from "@/lib/api/client";

const typedClient = createClient<paths>({ baseUrl: "", credentials: "include" });

export type AssistantRunActivity = components["schemas"]["AssistantRunActivityDto"];
export type AssistantRating = "helpful" | "unhelpful";

type RunUpdates = {
  signal: AbortSignal;
  onStarted: (data: { runId: string; threadId: string; parentThreadId?: string | null }) => void;
  onText: (text: string | null) => void;
};

type StreamEvent =
  | { type: "started"; data: Parameters<RunUpdates["onStarted"]>[0] }
  | { type: "text"; data: string }
  | { type: "reset"; data: null }
  | { type: "completed"; data: AssistantRunResponse }
  | { type: "cancelled"; data: AssistantRunActivity | null }
  | { type: "error"; data: { status: number; errorCode: string } };

async function readRunStream(response: Response, updates: RunUpdates) {
  const reader = response.body?.pipeThrough(new TextDecoderStream()).getReader();
  if (!reader) throw new Error("Assistant stream is missing");
  let buffer = "";
  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) throw new Error("Assistant stream ended before the response finished");
      buffer += value;
      let boundary = buffer.indexOf("\n\n");
      while (boundary >= 0) {
        const frame = buffer.slice(0, boundary);
        buffer = buffer.slice(boundary + 2);
        boundary = buffer.indexOf("\n\n");
        if (!frame.startsWith("data: ")) continue;
        const event = JSON.parse(frame.slice(6)) as StreamEvent;
        switch (event.type) {
          case "started": updates.onStarted(event.data); break;
          case "text": updates.onText(event.data); break;
          case "reset": updates.onText(null); break;
          case "completed": return event.data;
          case "cancelled": return { cancelled: true as const, activity: event.data };
          case "error": throw extractProblemError(event.data, event.data.status);
        }
      }
    }
  } finally {
    await reader.cancel().catch(() => {});
  }
}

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
      replacesRunId?: string | null;
    }, updates: RunUpdates) => {
      const csrf = await ensureCsrfToken();
      const body = {
        ...input,
        threadId: input.threadId ?? null,
        context: input.context ?? null,
        attachmentId: input.attachmentId ?? null,
      };
      const response = await fetch(`/api/workspaces/${encodeURIComponent(tenantId)}/entities/${encodeURIComponent(entityId)}/assistant/runs`, {
        method: "POST",
        credentials: "include",
        headers: { "X-CSRF-Token": csrf, "Content-Type": "application/json", Accept: "text/event-stream" },
        body: JSON.stringify(body),
        signal: updates.signal,
      });
      if (!response.ok) {
        const problem = await response.json().catch(() => undefined);
        throw extractProblemError(problem, response.status);
      }
      return response.headers.get("content-type")?.startsWith("text/event-stream")
        ? readRunStream(response, updates)
        : response.json() as Promise<AssistantRunResponse>;
    },
    cancel: async (runId: string) => {
      const csrf = await ensureCsrfToken();
      await unwrap(typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/assistant/runs/{runId}/cancel", {
        params: { path: { ...path, runId } },
        headers: { "X-CSRF-Token": csrf },
      }));
    },
    rate: async (runId: string, rating: AssistantRating) => {
      const csrf = await ensureCsrfToken();
      await unwrap(typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/assistant/runs/{runId}/rating", {
        params: { path: { ...path, runId } },
        headers: { "X-CSRF-Token": csrf },
        body: { rating },
      }));
    },
    uploadAttachment: async (file: File, signal?: AbortSignal) => {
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
          signal,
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
    thread: (threadId: string, signal?: AbortSignal) =>
      unwrap(
        typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/assistant/threads/{threadId}", {
          params: { path: { ...path, threadId } },
          cache: "no-store",
          signal,
        }),
      ),
  };
}
