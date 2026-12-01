import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { BudgetVsActualPanel } from "@/components/BudgetVsActualPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mockApi = vi.hoisted(() => ({
  listVersions: vi.fn(),
  getBudgetVsActual: vi.fn(),
}));

vi.mock("@/lib/api/budgets", () => ({
  budgetsApi: () => mockApi,
}));

describe("S27 BudgetVsActualPanel", () => {
  it("loads budget versions and displays budget vs actual variance table", async () => {
    mockApi.listVersions.mockResolvedValue([
      { budgetVersionId: "bv-1", fiscalYear: 2026, code: "FY26-V1", name: "Original", status: "LOCKED" },
    ]);
    mockApi.getBudgetVsActual.mockResolvedValue({
      budgetVersionId: "bv-1",
      budgetCode: "FY26-V1",
      budgetName: "Original",
      category: "ORIGINAL",
      fiscalYear: 2026,
      fromPeriodNumber: 1,
      toPeriodNumber: 12,
      totalBudgetRevenue: 2000000,
      totalActualRevenue: 2300000,
      totalBudgetExpense: 1000000,
      totalActualExpense: 950000,
      budgetNetIncome: 1000000,
      actualNetIncome: 1350000,
      netIncomeVariance: 350000,
      rows: [
        { accountId: "a-1", accountCode: "4100", accountName: "Sales", accountType: "REVENUE", budgetAmount: 2000000, actualAmount: 2300000, favorableVariance: 300000, variancePercent: 15 },
      ],
    });

    render(<LocaleProvider><BudgetVsActualPanel tenantId="t-1" entityId="e-1" /></LocaleProvider>);
    expect(await screen.findByText(/4100/)).toBeVisible();
    expect(screen.getByText(/FY26-V1/)).toBeVisible();
  });
});
