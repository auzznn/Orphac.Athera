import createClient from "openapi-fetch";
import type { components, paths } from "@/lib/api/schema";

const typedClient = createClient<paths>({ baseUrl: "", credentials: "include" });

async function csrfHeader(): Promise<Record<string, string>> {
  const res = await fetch("/api/auth/csrf", { credentials: "include", cache: "no-store" });
  const body = (await res.json()) as { token?: string };
  return body.token ? { "X-CSRF-Token": body.token } : {};
}

async function unwrap<T>(req: Promise<{ response: Response; error?: unknown; data?: T }>): Promise<T> {
  const res = await req;
  if (!res.response.ok) {
    const err = res.error as { detail?: string; title?: string } | undefined;
    throw new Error(err?.detail ?? err?.title ?? `Request failed (${res.response.status})`);
  }
  return res.data!;
}

export type InventoryAdjustmentDto = components["schemas"]["InventoryAdjustment"];
export type StockCountDto = components["schemas"]["StockCount"];
export type InventoryTransferOrderDto = components["schemas"]["InventoryTransferOrder"];

export function inventoryOperationsApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  const base = "/api/workspaces/{tenantId}/entities/{entityId}/inventory" as const;
  return {
    listAdjustments: () => unwrap(typedClient.GET(`${base}/adjustments`, { params: { path }, cache: "no-store" })),
    approveAdjustment: async (adjustmentId: string) =>
      unwrap(typedClient.POST(`${base}/adjustments/{adjustmentId}/approve`, { params: { path: { ...path, adjustmentId } }, headers: await csrfHeader() })),
    listCounts: () => unwrap(typedClient.GET(`${base}/counts`, { params: { path }, cache: "no-store" })),
    approveCount: async (stockCountId: string) =>
      unwrap(typedClient.POST(`${base}/counts/{stockCountId}/approve`, { params: { path: { ...path, stockCountId } }, headers: await csrfHeader() })),
    listTransferOrders: () => unwrap(typedClient.GET(`${base}/transfer-orders`, { params: { path }, cache: "no-store" })),
    dispatchTransferOrder: async (transferOrderId: string) =>
      unwrap(typedClient.POST(`${base}/transfer-orders/{transferOrderId}/dispatch`, { params: { path: { ...path, transferOrderId } }, headers: await csrfHeader() })),
    receiveTransferOrder: async (transferOrderId: string, receiptDate: string) =>
      unwrap(typedClient.POST(`${base}/transfer-orders/{transferOrderId}/receive`, { params: { path: { ...path, transferOrderId } }, headers: await csrfHeader(), body: { receiptDate } })),
  };
}
