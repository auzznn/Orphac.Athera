import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { CurrencyRatesPanel } from "@/components/CurrencyRatesPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mockApi = vi.hoisted(() => ({
  getOverview: vi.fn(),
  upsertCurrency: vi.fn(),
  createRate: vi.fn(),
  decideRate: vi.fn(),
  resolveRate: vi.fn(),
  updateFunctionalCurrency: vi.fn(),
}));

vi.mock("@/lib/api/currencies", () => ({
  currenciesApi: () => mockApi,
}));

describe("S28 CurrencyRatesPanel", () => {
  it("displays functional currency lock state, currencies, and exchange rates with approval action", async () => {
    mockApi.getOverview.mockResolvedValue({
      functionalCurrencyCode: "IDR",
      functionalCurrencyLocked: true,
      canManage: true,
      canApproveRates: true,
      currencies: [
        { currencyCode: "IDR", name: "Indonesian Rupiah", symbol: "Rp", decimalPlaces: 2, status: "ACTIVE", updatedAtUtc: "2026-09-01T00:00:00Z" },
        { currencyCode: "USD", name: "US Dollar", symbol: "$", decimalPlaces: 2, status: "ACTIVE", updatedAtUtc: "2026-09-01T00:00:00Z" },
      ],
      exchangeRates: [
        {
          exchangeRateId: "r-1",
          fromCurrencyCode: "USD",
          toCurrencyCode: "IDR",
          rateType: "ACCOUNTING",
          effectiveDate: "2026-09-01",
          rate: 16000,
          sourceReference: "BI-MID-2026-09-01",
          status: "DRAFT",
          createdByUserId: "u-1",
          approvedByUserId: null,
          approvedAtUtc: null,
          rejectionReason: null,
          createdAtUtc: "2026-09-01T00:00:00Z",
        },
      ],
    });

    render(<LocaleProvider><CurrencyRatesPanel tenantId="t-1" entityId="e-1" /></LocaleProvider>);
    expect(await screen.findByText("USD/IDR")).toBeVisible();
    expect(screen.getByText("BI-MID-2026-09-01")).toBeVisible();
    expect(screen.getByRole("button", { name: /Setujui|Approve/i })).toBeVisible();
  });
});
