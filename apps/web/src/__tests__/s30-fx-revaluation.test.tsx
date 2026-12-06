import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { FxRevaluationPanel } from "@/components/FxRevaluationPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mockApi = vi.hoisted(() => ({
  preview: vi.fn(),
  run: vi.fn(),
  listRuns: vi.fn(),
}));

vi.mock("@/lib/api/fx-revaluation", () => ({
  fxRevaluationApi: () => mockApi,
}));

describe("S30 FxRevaluationPanel", () => {
  it("renders open foreign-currency monetary positions, unrealized totals, and run history", async () => {
    mockApi.preview.mockResolvedValue({
      periodId: "p-1",
      periodCode: "2026-01",
      revaluationDate: "2026-01-31",
      reversalDate: "2026-02-01",
      functionalCurrencyCode: "IDR",
      snapshotHash: "abc123",
      totalUnrealizedGain: 600000,
      totalUnrealizedLoss: 250000,
      netUnrealizedAmount: 350000,
      canRun: true,
      blockers: [],
      lines: [
        {
          itemCategory: "AR_RECEIVABLE",
          accountId: "a-1",
          accountCode: "1200",
          accountName: "AR Control",
          sourceDocumentId: "d-1",
          sourceReference: "AR-2026-00001",
          partnerId: "c-1",
          currencyCode: "USD",
          foreignOpenAmount: 1000,
          historicalFunctionalAmount: 16000000,
          closingRate: 16500,
          revaluedFunctionalAmount: 16500000,
          unrealizedGainLoss: 500000,
        },
      ],
    });
    mockApi.listRuns.mockResolvedValue([
      {
        runId: "run-1",
        periodId: "p-1",
        closeCycle: 0,
        revaluationDate: "2026-01-31",
        reversalDate: "2026-02-01",
        status: "POSTED",
        snapshotHash: "abc123",
        revaluationJournalId: "j-1",
        reversalJournalId: "j-2",
        undoRevaluationJournalId: null,
        undoReversalJournalId: null,
        totalUnrealizedGain: 600000,
        totalUnrealizedLoss: 250000,
        netUnrealizedAmount: 350000,
        createdByUserId: "u-1",
        createdAtUtc: "2026-01-31T10:00:00Z",
        supersededAtUtc: null,
        supersededReason: null,
        idempotentReplay: false,
      },
    ]);

    render(<LocaleProvider><FxRevaluationPanel tenantId="t-1" entityId="e-1" periodId="p-1" canRun /></LocaleProvider>);
    expect(await screen.findByText("AR-2026-00001")).toBeVisible();
    expect(screen.getByText("POSTED")).toBeVisible();
    expect(screen.getByRole("button", { name: /Jalankan revaluasi kurs|Run FX revaluation/i })).toBeEnabled();
  });
});
