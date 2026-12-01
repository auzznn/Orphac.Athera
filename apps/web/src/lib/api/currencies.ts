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

export type CurrencyDto = components["schemas"]["CurrencyDto"];
export type ExchangeRateDto = components["schemas"]["ExchangeRateDto"];
export type CurrenciesOverviewResponse = components["schemas"]["CurrenciesOverviewResponse"];
export type ResolvedExchangeRateDto = components["schemas"]["ResolvedExchangeRateDto"];

export function currenciesApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  const csrfHeaders = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });

  return {
    getOverview: () =>
      unwrap(typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/currencies", {
        params: { path },
        cache: "no-store",
      })),
    upsertCurrency: async (body: components["schemas"]["UpsertCurrencyRequest"]) =>
      unwrap(typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/currencies", {
        params: { path },
        headers: await csrfHeaders(),
        body,
      })),
    createRate: async (body: components["schemas"]["CreateExchangeRateRequest"]) =>
      unwrap(typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/exchange-rates", {
        params: { path },
        headers: await csrfHeaders(),
        body,
      })),
    decideRate: async (rateId: string, body: components["schemas"]["DecideExchangeRateRequest"]) =>
      unwrap(typedClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/exchange-rates/{rateId}/decide", {
        params: { path: { ...path, rateId } },
        headers: await csrfHeaders(),
        body,
      })),
    resolveRate: (query: { fromCurrencyCode: string; toCurrencyCode?: string; rateType?: string; asOfDate: string }) =>
      unwrap(typedClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/exchange-rates/resolve", {
        params: { path, query },
        cache: "no-store",
      })),
    updateFunctionalCurrency: async (functionalCurrencyCode: string) =>
      unwrap(typedClient.PUT("/api/workspaces/{tenantId}/entities/{entityId}/finance/functional-currency", {
        params: { path },
        headers: await csrfHeaders(),
        body: { functionalCurrencyCode },
      })),
  };
}
