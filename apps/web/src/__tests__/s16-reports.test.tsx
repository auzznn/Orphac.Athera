import React from "react";
import { describe, it, expect, vi, beforeEach } from "vitest";
import { render, screen, fireEvent, waitFor } from "@testing-library/react";
import AccountingReportsPage from "@/app/(shell)/w/[tenantId]/[entityId]/reports/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import * as api from "@/lib/api/client";

vi.mock("next/navigation", () => ({
  useParams: () => ({
    tenantId: "11111111-1111-1111-1111-111111111111",
    entityId: "22222222-2222-2222-2222-222222222222",
  }),
}));

const BASE_OVERVIEW: api.AccountingReportsOverviewResponse = {
  canClosePeriod: true,
  canLockOrReopen: true,
  trialBalance: {
    periodId: "per-1",
    periodCode: "2026-11",
    startDate: "2026-11-01",
    endDate: "2026-11-30",
    totalOpeningDebit: 0,
    totalOpeningCredit: 0,
    totalPeriodDebit: 500000,
    totalPeriodCredit: 500000,
    totalEndingDebit: 500000,
    totalEndingCredit: 500000,
    isBalanced: true,
    rows: [
      {
        accountId: "acc-1120",
        accountCode: "1120",
        accountName: "Kas & Bank Operasional",
        accountType: "ASSET",
        normalBalance: "DEBIT",
        openingDebit: 0,
        openingCredit: 0,
        periodDebit: 500000,
        periodCredit: 0,
        endingDebit: 500000,
        endingCredit: 0,
      },
      {
        accountId: "acc-4000",
        accountCode: "4000",
        accountName: "Pendapatan Penjualan",
        accountType: "REVENUE",
        normalBalance: "CREDIT",
        openingDebit: 0,
        openingCredit: 0,
        periodDebit: 0,
        periodCredit: 500000,
        endingDebit: 0,
        endingCredit: 500000,
      },
    ],
  },
  profitAndLoss: {
    totalRevenue: 500000,
    totalExpense: 0,
    netIncome: 500000,
    revenueLines: [
      {
        accountId: "acc-4000",
        accountCode: "4000",
        accountName: "Pendapatan Penjualan",
        accountType: "REVENUE",
        amount: 500000,
      },
    ],
    expenseLines: [],
  },
  balanceSheet: {
    totalAssets: 500000,
    totalLiabilities: 0,
    totalEquity: 0,
    currentEarnings: 500000,
    priorYearsUnclosedEarnings: 0,
    totalLiabilitiesAndEquity: 500000,
    isBalanced: true,
    assetLines: [
      {
        accountId: "acc-1120",
        accountCode: "1120",
        accountName: "Kas & Bank Operasional",
        accountType: "ASSET",
        amount: 500000,
      },
    ],
    liabilityLines: [],
    equityLines: [],
  },
  cashFlow: {
    netIncome: 500000,
    operatingActivities: 0,
    investingActivities: 0,
    financingActivities: 0,
    netChangeInCash: 500000,
    openingCash: 0,
    closingCash: 500000,
    isReconciled: true,
    operatingLines: [],
    financingLines: [],
  },
  fromPeriodId: "per-1",
  toPeriodId: "per-1",
  reconciliations: [
    {
      purposeCode: "CASH_BANK_CONTROL",
      controlLabel: "Kas & Bank",
      accountCode: "1120",
      accountName: "Kas & Bank Operasional",
      accountId: "acc-1120",
      glBalance: 500000,
      subledgerBalance: 500000,
      varianceAmount: 0,
      status: "RECONCILED",
      openItemCount: 0,
      explanation: "Terekonsiliasi",
    },
  ],
  apAging: {
    currentAmount: 100000,
    days1To30Amount: 0,
    days31To60Amount: 0,
    days61To90Amount: 0,
    over90Amount: 0,
    totalOpenAmount: 100000,
    openItemCount: 1,
  },
  arAging: {
    currentAmount: 200000,
    days1To30Amount: 0,
    days31To60Amount: 0,
    days61To90Amount: 0,
    over90Amount: 0,
    totalOpenAmount: 200000,
    openItemCount: 1,
  },
  periods: [
    {
      periodId: "per-1",
      periodCode: "2026-11",
      fiscalYear: 2026,
      periodNumber: 11,
      startDate: "2026-11-01",
      endDate: "2026-11-30",
      status: "OPEN",
      closeNote: null,
      closedAtUtc: null,
    },
  ],
  closeReviews: [],
};

const RANGE_PERIODS: api.ReportPeriodDto[] = [
  { periodId: "per-1", periodCode: "2026-11", fiscalYear: 2026, periodNumber: 11, startDate: "2026-11-01", endDate: "2026-11-30", status: "OPEN", closeNote: null, closedAtUtc: null },
  { periodId: "per-10", periodCode: "2026-10", fiscalYear: 2026, periodNumber: 10, startDate: "2026-10-01", endDate: "2026-10-31", status: "CLOSED", closeNote: null, closedAtUtc: null },
  { periodId: "per-25", periodCode: "2025-12", fiscalYear: 2025, periodNumber: 12, startDate: "2025-12-01", endDate: "2025-12-31", status: "CLOSED", closeNote: null, closedAtUtc: null },
];

const CHECKLIST_READY: api.CloseChecklistDto = {
  periodId: "per-1",
  periodCode: "2026-11",
  periodStatus: "OPEN",
  closeCycle: 0,
  apLocked: false,
  arLocked: false,
  allLocked: false,
  canClose: true,
  items: [
    { code: "PRIOR_PERIODS_CLOSED", required: true, status: "DONE", detail: "", completedByDisplayName: null, completedAtUtc: null },
    { code: "AR_LOCKED", required: false, status: "OPTIONAL", detail: "", completedByDisplayName: null, completedAtUtc: null },
    { code: "DISPATCHED_UNINVOICED_REVIEWED", required: true, status: "NOT_APPLICABLE", detail: "", completedByDisplayName: null, completedAtUtc: null },
  ],
  dispatchedUninvoicedLines: [],
  standardCostVarianceLines: [],
};

const CHECKLIST_BLOCKED: api.CloseChecklistDto = {
  ...CHECKLIST_READY,
  canClose: false,
  items: [
    { code: "PRIOR_PERIODS_CLOSED", required: true, status: "BLOCKED", detail: "2026-10", completedByDisplayName: null, completedAtUtc: null },
    { code: "DISPATCHED_UNINVOICED_REVIEWED", required: true, status: "PENDING", detail: "", completedByDisplayName: null, completedAtUtc: null },
  ],
  dispatchedUninvoicedLines: [
    {
      shipmentLineId: "shl-1",
      shipmentNumber: "SHP-2026-11-00001",
      dispatchDate: "2026-11-19",
      customerName: "PT Pelanggan Jaya",
      itemCode: "ITM-01",
      itemName: "Baut M8",
      dispatchedQuantity: 4,
      invoicedQuantity: 0,
      uninvoicedQuantity: 4,
      uninvoicedCogsAmount: 400000,
    },
  ],
};

describe("S16 AccountingReportsPage", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    vi.spyOn(api, "listReopenRequests").mockResolvedValue({ items: [] });
    vi.spyOn(api, "fetchCloseChecklist").mockResolvedValue(CHECKLIST_READY);
  });

  it("renders 5-control reconciliation, trial balance drilldown, and statements", async () => {
    vi.spyOn(api, "fetchAccountingReportsOverview").mockResolvedValue(BASE_OVERVIEW);
    const drillSpy = vi.spyOn(api, "fetchAccountLedgerDrilldown").mockResolvedValue({
      accountId: "acc-1120",
      accountCode: "1120",
      accountName: "Kas & Bank Operasional",
      normalBalance: "DEBIT",
      entries: [
        {
          journalId: "jrn-1",
          journalNumber: "JRN-2026-00001",
          postingDate: "2026-11-19",
          entryKind: "STANDARD",
          sourceModule: "AR",
          sourceDocumentType: "CUSTOMER_RECEIPT",
          sourceDocumentId: "rcp-1",
          description: "Penerimaan pelanggan",
          debitAmount: 500000,
          creditAmount: 0,
          runningBalance: 500000,
        },
      ],
    });

    render(
      <LocaleProvider>
        <AccountingReportsPage />
      </LocaleProvider>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Kas & Bank Operasional/i)).toBeInTheDocument();
    });

    // Click drilldown
    fireEvent.click(screen.getByRole("button", { name: /Telusuri GL|Inspect GL/i }));
    await waitFor(() => {
      expect(drillSpy).toHaveBeenCalled();
      expect(screen.getByText("JRN-2026-00001")).toBeInTheDocument();
    });

    // Switch to Trial Balance tab
    fireEvent.click(screen.getByRole("tab", { name: /Neraca Saldo|Trial Balance/i }));
    expect(screen.getByText(/4000/)).toBeInTheDocument();

    // Switch to Statements tab
    fireEvent.click(screen.getByRole("tab", { name: /Laba Rugi|P&L/i }));
    expect(screen.getByText(/Laporan Posisi Keuangan|Balance Sheet/i)).toBeInTheDocument();
  });

  it("hides period mutation buttons when user is read-only", async () => {
    vi.spyOn(api, "fetchAccountingReportsOverview").mockResolvedValue({
      ...BASE_OVERVIEW,
      canClosePeriod: false,
      canLockOrReopen: false,
    });

    render(
      <LocaleProvider>
        <AccountingReportsPage />
      </LocaleProvider>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Mode baca saja|Read-only mode/i)).toBeInTheDocument();
    });

    expect(screen.queryByRole("button", { name: /Tutup Periode|Close Period/i })).toBeNull();
  });

  it("submits close period action through inline drawer", async () => {
    vi.spyOn(api, "fetchAccountingReportsOverview").mockResolvedValue(BASE_OVERVIEW);
    const closeSpy = vi.spyOn(api, "closeReportPeriod").mockResolvedValue({
      closeReviewId: "rev-1",
      periodId: "per-1",
      periodCode: "2026-11",
      actionType: "CLOSED",
      trialBalanceDebits: 500000,
      trialBalanceCredits: 500000,
      isTrialBalanceBalanced: true,
      reconciliationVarianceCount: 0,
      totalVarianceAmount: 0,
      unbilledGrniAmount: 0,
      reason: "Bulan selesai",
      createdAtUtc: "2026-11-19T08:00:00Z",
    });

    render(
      <LocaleProvider>
        <AccountingReportsPage />
      </LocaleProvider>,
    );

    await waitFor(() => {
      expect(screen.getByRole("button", { name: /Tutup Periode|Close Period/i })).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole("button", { name: /Tutup Periode|Close Period/i }));
    await waitFor(() => expect(screen.getByRole("button", { name: /Konfirmasi Tutup Periode|Confirm Close Period/i })).toBeEnabled());
    fireEvent.change(document.getElementById("period-action-note")!, { target: { value: "Bulan selesai" } });
    fireEvent.click(screen.getByRole("button", { name: /Konfirmasi Tutup Periode|Confirm Close Period/i }));

    await waitFor(() => {
      expect(closeSpy).toHaveBeenCalledWith(
        "11111111-1111-1111-1111-111111111111",
        "22222222-2222-2222-2222-222222222222",
        "per-1",
        { note: "Bulan selesai" },
      );
    });
  });

  it("S20 requests a same-year range and shows cash flow with prior-year earnings", async () => {
    const spy = vi.spyOn(api, "fetchAccountingReportsOverview").mockResolvedValue({
      ...BASE_OVERVIEW,
      periods: RANGE_PERIODS,
      balanceSheet: { ...BASE_OVERVIEW.balanceSheet, priorYearsUnclosedEarnings: 1250000 },
      cashFlow: {
        ...BASE_OVERVIEW.cashFlow,
        operatingLines: [
          { accountId: "acc-2100", accountCode: "2100", accountName: "Utang Usaha", accountType: "LIABILITY", amount: 75000 },
        ],
      },
    });

    render(
      <LocaleProvider>
        <AccountingReportsPage />
      </LocaleProvider>,
    );

    const from = await screen.findByLabelText("Dari periode");
    const fromValues = Array.from((from as HTMLSelectElement).options).map((o) => o.value);
    expect(fromValues).toEqual(["per-10", "per-1"]); // other fiscal years are not offered

    fireEvent.click(screen.getByRole("button", { name: "Tahun berjalan (YTD)" }));
    await waitFor(() =>
      expect(spy).toHaveBeenLastCalledWith(expect.any(String), expect.any(String), { toPeriodId: "per-1", fromPeriodId: "per-10" }),
    );

    fireEvent.click(screen.getByRole("tab", { name: /Laba Rugi|P&L/i }));
    expect(screen.getByText("Arus Kas (Metode Tidak Langsung)")).toBeInTheDocument();
    expect(screen.getByText("Arus kas cocok dengan perubahan saldo kas")).toBeInTheDocument();
    expect(screen.getByText(/Utang Usaha/)).toBeInTheDocument();
    expect(screen.getByText("Laba / (Rugi) tahun lalu belum ditutup")).toBeInTheDocument();
  });

  it("S21 shows the ordered close checklist, blocks close and records the dispatched-uninvoiced review", async () => {
    vi.spyOn(api, "fetchAccountingReportsOverview").mockResolvedValue(BASE_OVERVIEW);
    vi.spyOn(api, "fetchCloseChecklist").mockResolvedValue(CHECKLIST_BLOCKED);
    const ackSpy = vi.spyOn(api, "acknowledgeDispatchedUninvoiced").mockResolvedValue(undefined);
    const closeSpy = vi.spyOn(api, "closeReportPeriod");

    render(
      <LocaleProvider>
        <AccountingReportsPage />
      </LocaleProvider>,
    );
    fireEvent.click(await screen.findByRole("button", { name: /Tutup Periode|Close Period/i }));

    expect(await screen.findByText("Daftar periksa penutupan (berurutan)")).toBeInTheDocument();
    expect(screen.getByText("Masih terbuka: 2026-10")).toBeInTheDocument();
    expect(screen.getByText("SHP-2026-11-00001")).toBeInTheDocument();
    expect(screen.getByText("Selesaikan item wajib di atas sebelum menutup periode.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Konfirmasi Tutup Periode|Confirm Close Period/i })).toBeDisabled();

    fireEvent.click(screen.getByRole("button", { name: "Tandai sudah ditinjau" }));
    expect(await screen.findByText("Tuliskan catatan tinjauan.")).toBeInTheDocument();
    expect(ackSpy).not.toHaveBeenCalled();
    fireEvent.change(document.getElementById("dispatched-ack-note")!, { target: { value: "Faktur menyusul 2 Des" } });
    fireEvent.click(screen.getByRole("button", { name: "Tandai sudah ditinjau" }));
    await waitFor(() =>
      expect(ackSpy).toHaveBeenCalledWith("11111111-1111-1111-1111-111111111111", "22222222-2222-2222-2222-222222222222", "per-1", "Faktur menyusul 2 Des"),
    );
    expect(closeSpy).not.toHaveBeenCalled();
  });

  it("S21 lists reopen requests; approvers need a note, requesters may only cancel", async () => {
    vi.spyOn(api, "fetchAccountingReportsOverview").mockResolvedValue(BASE_OVERVIEW);
    const base: api.ReopenRequestDto = {
      requestId: "rq-1",
      kind: "PERIOD_REOPEN",
      status: "PENDING",
      targetPeriodId: "per-10",
      targetPeriodCode: "2026-10",
      fiscalYear: 2026,
      reason: "2026-10: Biaya bank terlewat",
      requestedByUserId: "u-siti",
      requestedByDisplayName: "Siti Rahayu",
      requestedAtUtc: "2026-11-20T03:00:00Z",
      decidedByDisplayName: null,
      decidedAtUtc: null,
      decisionReason: null,
      canDecide: true,
      canCancel: false,
      affectedPeriodCodes: ["2026-10", "2026-11"],
    };
    vi.spyOn(api, "listReopenRequests").mockResolvedValue({
      items: [base, { ...base, requestId: "rq-2", targetPeriodCode: "2026-09", canDecide: false, canCancel: true, affectedPeriodCodes: ["2026-09"] }],
    });
    const decideSpy = vi.spyOn(api, "decideReopenRequest").mockResolvedValue({ ...base, status: "APPROVED" });

    render(
      <LocaleProvider>
        <AccountingReportsPage />
      </LocaleProvider>,
    );

    expect(await screen.findByText("Permintaan buka kembali")).toBeInTheDocument();
    expect(screen.getByText("2026-10, 2026-11")).toBeInTheDocument();
    expect(screen.getAllByRole("button", { name: "Setujui & buka kembali" })).toHaveLength(1);
    expect(screen.getByRole("button", { name: "Batalkan permintaan" })).toBeInTheDocument();
    expect(screen.getByText(/orang lain dengan izin persetujuan periode/)).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Setujui & buka kembali" }));
    expect(await screen.findByText("Tuliskan catatan keputusan.")).toBeInTheDocument();
    expect(decideSpy).not.toHaveBeenCalled();
    fireEvent.change(screen.getByLabelText("Catatan keputusan (wajib)"), { target: { value: "Disetujui" } });
    fireEvent.click(screen.getByRole("button", { name: "Setujui & buka kembali" }));
    await waitFor(() =>
      expect(decideSpy).toHaveBeenCalledWith("11111111-1111-1111-1111-111111111111", "22222222-2222-2222-2222-222222222222", "rq-1", "APPROVED", "Disetujui"),
    );
  });
});
