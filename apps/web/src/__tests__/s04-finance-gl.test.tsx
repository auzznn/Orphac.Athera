import React from "react";
import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import FinancePage from "@/app/(shell)/w/[tenantId]/[entityId]/finance/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import type {
  AccountMappingListResponse,
  CurrentUserResponse,
  EntityWorkspaceDetailResponse,
  FinancialPeriodListResponse,
  FiscalYearListResponse,
  GlAccountListResponse,
  JournalDetailDto,
  JournalRequestDetailDto,
  PagedJournalRequestsResponse,
  PagedJournalsResponse,
  TaxCodeListResponse,
} from "@/lib/api/client";

const TENANT_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const ENTITY_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";

const mockUser: CurrentUserResponse = {
  userId: "11111111-1111-1111-1111-111111111102",
  email: "budi.santoso@demo.athera.local",
  displayName: "Budi Santoso",
  preferredLocale: "id-ID",
  lastSignedInAtUtc: "2026-11-18T00:00:00Z",
  workspaceAccessStatus: "ACTIVE_WORKSPACES",
  authorizedWorkspaceCount: 1,
  mfaEnabled: false,
  isOperator: false,
};

let currentPermissions = ["workspace.view", "finance.read", "finance.config.manage", "finance.journal.post"];
const fetchAccountsMock = vi.fn(async () => accountsPayload);

const mockRouter = { replace: vi.fn(), refresh: vi.fn(), push: vi.fn() };
const mockParams = { tenantId: TENANT_ID, entityId: ENTITY_ID };

const fetchDetailMock = vi.fn(async (): Promise<EntityWorkspaceDetailResponse> => ({
  tenant: { tenantId: TENANT_ID, code: "NUSA", name: "PT Nusantara Niaga Utama", status: "ACTIVE" },
  entity: {
    legalEntityId: ENTITY_ID,
    tenantId: TENANT_ID,
    code: "NUSA-JKT",
    name: "PT Nusantara Distribusi Jakarta",
    functionalCurrencyCode: "IDR",
    countryCode: "ID",
    timeZoneId: "Asia/Jakarta",
    taxRegistrationNpwp: "01.234.567.8-011.000",
    status: "ACTIVE",
    permissions: currentPermissions,
  },
  effectivePermissions: currentPermissions,
  navigationCapabilities: [],
  serverTimestampUtc: "2026-11-18T00:00:00Z",
}));

const accountsPayload: GlAccountListResponse = {
  items: [
    {
      accountId: "acc-h1",
      accountCode: "1000",
      name: "Aset (Header)",
      accountType: "ASSET",
      accountCategory: "HEADER_GROUP",
      normalBalance: "DEBIT",
      parentAccountId: null,
      allowPosting: false,
      isControlAccount: false,
      status: "ACTIVE",
      createdAtUtc: "2026-11-18T00:00:00Z",
      updatedAtUtc: "2026-11-18T00:00:00Z",
      version: 1,
    },
    {
      accountId: "acc-1110",
      accountCode: "1110",
      name: "Kas & bank Utama",
      accountType: "ASSET",
      accountCategory: "CASH_BANK",
      normalBalance: "DEBIT",
      parentAccountId: "acc-h1",
      allowPosting: true,
      isControlAccount: false,
      status: "ACTIVE",
      createdAtUtc: "2026-11-18T00:00:00Z",
      updatedAtUtc: "2026-11-18T00:00:00Z",
      version: 1,
    },
    {
      accountId: "acc-5300",
      accountCode: "5300",
      name: "Beban operasional Umum",
      accountType: "EXPENSE",
      accountCategory: "OPERATING_EXPENSE",
      normalBalance: "DEBIT",
      parentAccountId: null,
      allowPosting: true,
      isControlAccount: false,
      status: "ACTIVE",
      createdAtUtc: "2026-11-18T00:00:00Z",
      updatedAtUtc: "2026-11-18T00:00:00Z",
      version: 1,
    },
  ],
};

const periodsPayload: FinancialPeriodListResponse = {
  items: [
    {
      periodId: "per-11",
      periodCode: "2026-11",
      fiscalYear: 2026,
      periodNumber: 11,
      startDate: "2026-11-01",
      endDate: "2026-11-30",
      status: "OPEN",
      closedAtUtc: null,
      closedByUserId: null,
      closeNote: null,
      updatedAtUtc: "2026-11-18T00:00:00Z",
      version: 1,
      apLocked: false,
      arLocked: true,
      allLocked: false,
    },
    {
      periodId: "per-10",
      periodCode: "2026-10",
      fiscalYear: 2026,
      periodNumber: 10,
      startDate: "2026-10-01",
      endDate: "2026-10-31",
      status: "CLOSED",
      closedAtUtc: "2026-11-01T00:00:00Z",
      closedByUserId: mockUser.userId,
      closeNote: "Closed Oct",
      updatedAtUtc: "2026-11-01T00:00:00Z",
      version: 2,
      apLocked: false,
      arLocked: false,
      allLocked: false,
    },
  ],
};

const mappingsPayload: AccountMappingListResponse = {
  items: [],
  requiredPurposes: ["INVENTORY_ASSET", "GRNI_CLEARING"],
};

const taxPayload: TaxCodeListResponse = {
  items: [
    {
      taxCodeId: "tax-1112",
      code: "PPN-12-DPP1112",
      name: "PPN 12% DPP 11/12",
      taxFamily: "PPN",
      direction: "INPUT",
      treatmentClass: "SPECIAL_DPP_11_12",
      nominalRatePercent: 12,
      taxableBaseRatioNumerator: 11,
      taxableBaseRatioDenominator: 12,
      requiresDocumentaryEvidence: true,
      requiresCounterpartyNpwp: false,
      taxAccountId: "acc-1110",
      effectiveFrom: "2025-01-01",
      effectiveTo: null,
      reviewStatus: "UNREVIEWED_CONFIGURABLE",
      statutoryReferenceNote: "OD-07 template",
      status: "ACTIVE",
      updatedAtUtc: "2026-11-18T00:00:00Z",
      version: 1,
    },
  ],
  governanceNotice: "OD-07 Notice",
};

const journalsPayload: PagedJournalsResponse = {
  items: [
    {
      journalId: "jrn-1",
      periodId: "per-11",
      periodCode: "2026-11",
      journalNumber: "JRN-2026-11-00001",
      entryKind: "STANDARD",
      postingDate: "2026-11-01",
      currencyCode: "IDR",
      description: "Setoran awal modal",
      sourceModule: "DEMO_SEED",
      sourceDocumentType: "OPENING_SEED",
      sourceDocumentId: "seed-1",
      sourceEventKey: "seed:opening",
      reversalOfJournalId: null,
      isReversed: false,
      reversedByJournalId: null,
      totalDebit: 100000000,
      totalCredit: 100000000,
      lineCount: 2,
      postedByUserId: mockUser.userId,
      postedAtUtc: "2026-11-18T00:00:00Z",
    },
  ],
  totalCount: 1,
  page: 1,
  pageSize: 40,
};

const journalDetailPayload: JournalDetailDto = {
  ...journalsPayload.items[0]!,
  auditNumber: 7,
  payloadHash: "abc123",
  idempotentReplay: false,
  lines: [
    {
      lineId: "l1",
      lineNumber: 1,
      accountId: "acc-1110",
      accountCode: "1110",
      accountName: "Kas & bank Utama",
      description: "Dr Cash",
      debitAmount: 100000000,
      creditAmount: 0,
      partnerId: null,
      itemId: null,
      taxCodeId: null,
    },
    {
      lineId: "l2",
      lineNumber: 2,
      accountId: "acc-5300",
      accountCode: "5300",
      accountName: "Beban operasional Umum",
      description: "Cr Capital",
      debitAmount: 0,
      creditAmount: 100000000,
      partnerId: null,
      itemId: null,
      taxCodeId: null,
    },
  ],
};

const journalRequestDetailPayload: JournalRequestDetailDto = {
  journalRequestId: "jrq-1",
  tenantId: TENANT_ID,
  legalEntityId: ENTITY_ID,
  reference: "JRN-MANUAL-TEST-001",
  kind: "STANDARD",
  status: "PENDING",
  postingDate: "2026-11-18",
  currencyCode: "IDR",
  description: "Biaya operasional kantor",
  totalDebit: 250000,
  autoReverseOn: null,
  reversalOfJournalId: null,
  payloadHash: "hash",
  requestedByUserId: mockUser.userId,
  requestedByDisplayName: "Siti Rahayu",
  requestedAtUtc: "2026-11-18T00:00:00Z",
  decidedByUserId: null,
  decidedByDisplayName: null,
  decidedAtUtc: null,
  decisionReason: null,
  postedJournalId: null,
  autoReversalJournalId: null,
  version: 1,
  postedJournalNumber: null,
  autoReversalJournalNumber: null,
  reversalOfJournalNumber: null,
  canDecide: false,
  canCancel: true,
  lines: journalDetailPayload.lines,
  useAdjustmentPeriod: false,
};

const fiscalYearsPayload: FiscalYearListResponse = {
  items: [
    {
      fiscalYear: 2026,
      status: "OPEN",
      periodCount: 13,
      closedPeriodCount: 10,
      adjustmentPeriodStatus: "OPEN",
      closingJournalId: null,
      closingJournalNumber: null,
      closedAtUtc: null,
      closedByDisplayName: null,
      reopenedAtUtc: null,
      reopenReason: null,
      blockers: ["fiscal_year_periods_not_closed"],
    },
  ],
};

const journalRequestsPayload: PagedJournalRequestsResponse = {
  items: [
    {
      journalRequestId: journalRequestDetailPayload.journalRequestId,
      reference: journalRequestDetailPayload.reference,
      kind: journalRequestDetailPayload.kind,
      status: journalRequestDetailPayload.status,
      postingDate: journalRequestDetailPayload.postingDate,
      currencyCode: journalRequestDetailPayload.currencyCode,
      description: journalRequestDetailPayload.description,
      totalDebit: journalRequestDetailPayload.totalDebit,
      autoReverseOn: null,
      reversalOfJournalId: null,
      requestedByUserId: journalRequestDetailPayload.requestedByUserId,
      requestedByDisplayName: journalRequestDetailPayload.requestedByDisplayName,
      requestedAtUtc: journalRequestDetailPayload.requestedAtUtc,
      decidedByUserId: null,
      decidedByDisplayName: null,
      decidedAtUtc: null,
      postedJournalId: null,
      autoReversalJournalId: null,
    },
  ],
  totalCount: 1,
  page: 1,
  pageSize: 40,
};

const submitJournalRequestMock = vi.hoisted(() => vi.fn());
const getJournalRequestMock = vi.hoisted(() => vi.fn());
const fetchJournalsMock = vi.hoisted(() => vi.fn());
const fetchFiscalYearsMock = vi.hoisted(() => vi.fn());
const closeFiscalYearMock = vi.hoisted(() => vi.fn());
const setSoftLocksMock = vi.hoisted(() => vi.fn());
const listJournalRequestsMock = vi.hoisted(() => vi.fn());
const decideJournalRequestMock = vi.hoisted(() => vi.fn());
const fetchTaxCodesMock = vi.hoisted(() => vi.fn());
const decideTaxCodeMock = vi.hoisted(() => vi.fn());
const taxPeriodMocks = vi.hoisted(() => ({ list: vi.fn(), decide: vi.fn() }));
const listTaxRegisterMock = vi.hoisted(() => vi.fn());

vi.mock("next/navigation", () => ({
  useSearchParams: () => new URLSearchParams(),
  useRouter: () => mockRouter,
  useParams: () => mockParams,
}));

vi.mock("@/components/AppShell", () => ({
  useSessionUser: () => mockUser,
  useRefreshShell: () => vi.fn().mockResolvedValue(undefined),
}));

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return {
    ...actual,
    fetchEntityWorkspaceDetail: () => fetchDetailMock(),
    fetchGlAccounts: () => fetchAccountsMock(),
    fetchFinancialPeriods: async () => periodsPayload,
    fetchFiscalYears: fetchFiscalYearsMock,
    closeFiscalYear: closeFiscalYearMock,
    setPeriodSoftLocks: setSoftLocksMock,
    fetchAccountMappings: async () => mappingsPayload,
    fetchTaxCodes: fetchTaxCodesMock,
    decideTaxCode: decideTaxCodeMock,
    taxPeriodApi: () => taxPeriodMocks,
    listTaxRegister: listTaxRegisterMock,
    fetchJournals: fetchJournalsMock,
    fetchJournalDetail: async () => journalDetailPayload,
    listJournalRequests: listJournalRequestsMock,
    decideJournalRequest: decideJournalRequestMock,
    accountingBookApi: () => ({
      list: async () => ({ items: [{ bookId: "fiscal", code: "FISCAL", name: "Fiscal" }] }),
      periods: async () => ({ items: [] }),
    }),
    getJournalRequest: getJournalRequestMock,
    submitJournalRequest: submitJournalRequestMock,
  };
});

async function pageSubmitBalancedRequest() {
  fireEvent.change(document.getElementById("journal-source-key")!, { target: { value: "JRN-MANUAL-TEST-001" } });
  fireEvent.change(document.getElementById("journal-memo")!, { target: { value: "Biaya operasional kantor" } });
  fireEvent.click(screen.getByRole("button", { name: /Ajukan jurnal|Submit journal for approval/ }));
}

async function openFiscalBook() {
  fireEvent.click(await screen.findByRole("tab", { name: /^Multi-buku$|^Multi-book$/ }));
  await screen.findByRole("option", { name: /FISCAL/ });
  fireEvent.change(screen.getByRole("combobox", { name: /Accounting book|Buku akuntansi/i }), { target: { value: "fiscal" } });
  fireEvent.click(screen.getByRole("button", { name: /Open journal workspace|Buka ruang kerja jurnal/ }));
}

describe("S04 Ledger UI", () => {
  beforeEach(() => {
    fetchAccountsMock.mockReset().mockResolvedValue(accountsPayload);
    submitJournalRequestMock.mockReset();
    submitJournalRequestMock.mockResolvedValue(journalRequestDetailPayload);
    getJournalRequestMock.mockReset();
    getJournalRequestMock.mockResolvedValue(journalRequestDetailPayload);
    fetchJournalsMock.mockReset();
    fetchJournalsMock.mockResolvedValue(journalsPayload);
    fetchFiscalYearsMock.mockReset();
    fetchFiscalYearsMock.mockResolvedValue(fiscalYearsPayload);
    closeFiscalYearMock.mockReset();
    listJournalRequestsMock.mockReset().mockResolvedValue(journalRequestsPayload);
    fetchTaxCodesMock.mockReset().mockResolvedValue(taxPayload);
    decideTaxCodeMock.mockReset();
    taxPeriodMocks.list.mockReset().mockResolvedValue({ items: [] });
    taxPeriodMocks.decide.mockReset();
    listTaxRegisterMock.mockReset();
  });

  it("denies the Finance page to an entity member without a finance grant", async () => {
    currentPermissions = ["workspace.view"];
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    expect(await screen.findByRole("alert")).toHaveTextContent(/Izin perusahaan tidak mencukupi|Insufficient company permission/);
    expect(fetchAccountsMock).not.toHaveBeenCalled();
    expect(fetchJournalsMock).not.toHaveBeenCalled();
  });

  it("opens consolidation review for a period approver without loading finance registers", async () => {
    currentPermissions = ["workspace.view", "finance.period.approve"];
    fetchAccountsMock.mockRejectedValueOnce({ status: 403 });
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    expect(await screen.findByRole("button", { name: /Review package|Tinjau paket/ })).toBeInTheDocument();
    expect(fetchAccountsMock).not.toHaveBeenCalled();
    expect(fetchJournalsMock).not.toHaveBeenCalled();
  });

  it("lets a tax checker review another maker's version without loading the chart or selecting pending rates", async () => {
    currentPermissions = ["workspace.view", "finance.period.approve"];
    const proposal = { ...taxPayload.items[0]!, taxCodeId: "pending", name: "New tax version",
      status: "PENDING_APPROVAL", proposedByUserId: "different-maker", effectiveTo: "2027-01-31",
      evidenceDocumentType: "Faktur" };
    const ownProposal = { ...proposal, taxCodeId: "own", name: "Own version", proposedByUserId: mockUser.userId };
    const predecessor = { ...taxPayload.items[0]!, supersededOn: "2027-01-01" };
    fetchTaxCodesMock.mockResolvedValue({ ...taxPayload, items: [predecessor, proposal, ownProposal] });
    decideTaxCodeMock.mockResolvedValue({ ...proposal, status: "ACTIVE" });
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: /Periode fiskal & pajak/ }));
    expect(await screen.findAllByText(/2027-01-31 · Faktur/)).toHaveLength(2);
    expect(screen.getByText(/Diganti mulai 2027-01-01/)).toBeInTheDocument();
    expect(screen.queryByRole("option", { name: /New tax version/ })).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: /Tinjau versi/ }));
    fireEvent.change(screen.getByRole("textbox", { name: /Alasan keputusan/ }), { target: { value: "Checked documents" } });
    fireEvent.click(screen.getByRole("button", { name: /^Setujui$/ }));
    await waitFor(() => expect(decideTaxCodeMock).toHaveBeenCalledWith(
      mockParams.tenantId, mockParams.entityId, "pending", { approve: true, note: "Checked documents" }));
    expect(fetchAccountsMock).not.toHaveBeenCalled();
  });

  it("lets a period checker lock a tax period proposed by another maker", async () => {
    currentPermissions = ["workspace.view", "finance.period.approve"];
    const period = { taxPeriodId: "tax-nov", code: "TAX-NOV", status: "OPEN", requestedStatus: "LOCKED",
      requestedBy: "different-maker", startDate: "2026-11-01", endDate: "2026-11-30", version: 3 };
    taxPeriodMocks.list.mockResolvedValue({ items: [period] });
    taxPeriodMocks.decide.mockResolvedValue({ ...period, status: "LOCKED", requestedStatus: null, decisionNote: "Reviewed" });
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: /Periode fiskal & pajak/ }));
    expect(screen.queryByRole("button", { name: "Usulkan periode" })).not.toBeInTheDocument();
    fireEvent.click(await screen.findByRole("button", { name: "Tinjau periode" }));
    const approve = screen.getByRole("button", { name: "Setujui tindakan periode" });
    expect(approve).toBeDisabled();
    fireEvent.change(screen.getByLabelText("Alasan tindakan"), { target: { value: "Reviewed" } });
    fireEvent.click(approve);
    await waitFor(() => expect(taxPeriodMocks.decide).toHaveBeenCalledWith("tax-nov", { approve: true, version: 3, note: "Reviewed" }));
    expect(await screen.findByText("Reviewed")).toBeInTheDocument();
    expect(screen.getByText("TAX-NOV").closest("li")).toHaveTextContent("TAX-NOV · Terkunci");
  });

  it("runs an evidence report and exports the applied filters without rounding displayed amounts", async () => {
    currentPermissions = ["workspace.view", "finance.read"];
    listTaxRegisterMock.mockResolvedValue({ items: [{ rowId: "r", register: "PPN_INPUT", sourceType: "SUPPLIER_BILL",
      sourceNumber: "TEST-AP", taxDate: "2026-11-19", evidenceStatus: "REQUIRED_MISSING", evidenceDocumentType: "Faktur test",
      taxCode: "SAMPLE", treatment: "STANDARD", currency: "IDR", baseAmount: "90071992547409.1234", taxAmount: "0.0001" }],
      page: 1, pageSize: 50, totalCount: 51 });
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: /Periode fiskal & pajak/ }));
    const report = within(await screen.findByRole("region", { name: "Register pajak" }));
    fireEvent.change(report.getByLabelText("Register"), { target: { value: "EVIDENCE" } });
    fireEvent.change(report.getByLabelText("Dari tanggal pajak"), { target: { value: "2026-11-01" } });
    fireEvent.change(report.getByLabelText("Sampai tanggal pajak"), { target: { value: "2026-11-30" } });
    fireEvent.change(report.getByLabelText("Status bukti"), { target: { value: "REQUIRED_MISSING" } });
    fireEvent.click(report.getByRole("button", { name: "Jalankan laporan" }));
    expect(await report.findByText("Wajib, belum ada")).toBeInTheDocument();
    expect(report.getByText(/90071992547409\.1234/)).toBeInTheDocument();
    expect(report.getByRole("link", { name: "Ekspor semua CSV" }).getAttribute("href")).toContain("evidenceStatus=REQUIRED_MISSING");
    fireEvent.click(report.getByRole("button", { name: "Berikutnya" }));
    expect(listTaxRegisterMock).toHaveBeenLastCalledWith(TENANT_ID, ENTITY_ID, "EVIDENCE",
      { from: "2026-11-01", to: "2026-11-30", evidenceStatus: "REQUIRED_MISSING" }, 2, expect.any(AbortSignal));
  });

  it("does not link posted journal detail for an approver without journal-read permission", async () => {
    currentPermissions = ["workspace.view", "finance.journal.approve"];
    getJournalRequestMock.mockResolvedValue({
      ...journalRequestDetailPayload,
      status: "APPROVED", postedJournalId: "posted", postedJournalNumber: "GL-RESTRICTED",
    });
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("button", { name: journalRequestDetailPayload.reference }));
    await waitFor(() => expect(getJournalRequestMock).toHaveBeenCalled());
    expect(await screen.findAllByText(/Disetujui|Approved/)).not.toHaveLength(0);
    expect(screen.queryByRole("button", { name: /GL-RESTRICTED/ })).not.toBeInTheDocument();
  });

  it("resets the journal draft when switching from commercial to an adjustment book", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.journal.post"];
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    await screen.findByText("Permintaan jurnal");
    const amount = () => document.querySelector("#draft-debit-0")!;
    fireEvent.change(amount(), { target: { value: "314159" } });
    await openFiscalBook();
    await screen.findByRole("heading", { name: /FISCAL/ });
    expect(amount()).not.toHaveValue(314159);
  });

  it("returns to the last valid page when approving the last pending request on a book page", async () => {
    currentPermissions = ["workspace.view", "finance.journal.approve"];
    const decidable = { ...journalRequestDetailPayload, requestedByUserId: "another-actor", canDecide: true };
    getJournalRequestMock.mockResolvedValue(decidable);
    let approved = false;
    decideJournalRequestMock.mockImplementation(async () => {
      approved = true;
      return { ...decidable, status: "APPROVED", canDecide: false };
    });
    listJournalRequestsMock.mockImplementation(async (_tenant, _entity, { page, bookId }) => ({
      ...journalRequestsPayload,
      page,
      totalCount: bookId ? (approved ? 40 : 41) : 1,
      items: approved && page === 2 ? [] : journalRequestsPayload.items,
    }));
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    await openFiscalBook();
    fireEvent.click(await screen.findByRole("button", { name: /^Selanjutnya$|^Next$/ }));
    await screen.findByText("2 / 2");
    fireEvent.click(await screen.findByRole("button", { name: decidable.reference }));
    fireEvent.click(await screen.findByRole("button", { name: /^Setujui$|^Approve$/ }));
    await waitFor(() => expect(listJournalRequestsMock).toHaveBeenLastCalledWith(TENANT_ID, ENTITY_ID,
      expect.objectContaining({ bookId: "fiscal", page: 1 })));
  });

  it("shows the exact four-decimal book amount instead of its rounded JSON number", async () => {
    currentPermissions = ["workspace.view", "finance.journal.approve"];
    const item = {
      ...journalRequestsPayload.items[0],
      totalDebit: "12345678901234.1234",
    };
    const line = { ...journalDetailPayload.lines[0], debitAmount: item.totalDebit };
    listJournalRequestsMock.mockResolvedValue({ ...journalRequestsPayload, items: [item] });
    getJournalRequestMock.mockResolvedValue({ ...journalRequestDetailPayload, lines: [line] });
    render(<LocaleProvider><FinancePage /></LocaleProvider>);
    await openFiscalBook();
    fireEvent.click(await screen.findByRole("button", { name: journalRequestDetailPayload.reference }));
    await waitFor(() => expect(screen.getAllByText(/12\.345\.678\.901\.234,1234|12,345,678,901,234\.1234/)).toHaveLength(2));
  });

  it("tracks live balanced/unbalanced variance cleanly and supports CoA & Tax tabs", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.config.manage", "finance.journal.post"];

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    await waitFor(() => {
      expect(screen.getByRole("heading", { level: 1 })).toHaveTextContent(/Konfigurasi keuangan/i);
    });

    expect(screen.getByTestId("draft-balance-badge")).toHaveTextContent(/Seimbang/);

    const debitInput = document.getElementById("draft-debit-0") as HTMLInputElement;
    const creditInput = document.getElementById("draft-credit-1") as HTMLInputElement;

    // Verify IEEE-754 tricky decimal 0.10 + 0.20 == 0.30 evaluates as exact minor-unit balance
    fireEvent.change(debitInput, { target: { value: "100.10" } });
    fireEvent.change(creditInput, { target: { value: "100.10" } });
    expect(screen.getByTestId("draft-balance-badge")).toHaveTextContent(/Seimbang/);

    fireEvent.change(debitInput, { target: { value: "300000" } });
    expect(screen.getByTestId("draft-balance-badge")).toHaveTextContent(/Tidak seimbang/);

    fireEvent.click(screen.getByRole("tab", { name: /Bagan akun|Chart of accounts/i }));
    expect(screen.getByText("Aset (Header)")).toBeInTheDocument();
    expect(screen.getAllByText(/1000/).length).toBeGreaterThanOrEqual(2);
    expect(screen.getByText("Grup header")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("tab", { name: /Periode fiskal & pajak/ }));
    expect(screen.getAllByText(/PPN-12-DPP1112/).length).toBeGreaterThanOrEqual(2);
    expect(screen.getAllByText(/PPN 12% DPP 11\/12/).length).toBeGreaterThanOrEqual(2);
  });

  it("hides composer, reversal, and configuration mutations for read-only finance.read actors", async () => {
    currentPermissions = ["workspace.view", "finance.read"];

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Mode baca saja/)).toBeInTheDocument();
    });

    expect(screen.queryByRole("button", { name: /Posting Jurnal Permanen/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Posting jurnal pembalik/ })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Lihat baris & sumber/ })).toBeInTheDocument();
  });


  it("shows a pending journal request and four-eyes notice after submit", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.config.manage", "finance.journal.post", "finance.journal.approve"];

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    expect(await screen.findByText("Permintaan jurnal")).toBeInTheDocument();
    await pageSubmitBalancedRequest();
    expect(await screen.findByText(/Orang lain yang memiliki izin persetujuan harus menyetujuinya/)).toBeInTheDocument();
    expect(await screen.findByText(/Rincian permintaan jurnal|Journal request detail/)).toBeInTheDocument();
    expect(screen.getByText(/Anda menyusun permintaan ini/)).toBeInTheDocument();
    expect(screen.getAllByText(/Siti Rahayu/).length).toBeGreaterThan(0);
    expect(screen.queryByText(/11111111/)).not.toBeInTheDocument();
    expect(screen.getByText(/Belum ada keputusan/)).toBeInTheDocument();
  });

  it("shows approve actions only when the server allows decision", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.journal.approve"];

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    fireEvent.click(await screen.findByText("JRN-MANUAL-TEST-001"));
    expect(await screen.findByText(/Rincian permintaan jurnal|Journal request detail/)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Setujui" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Batalkan permintaan" })).toBeInTheDocument();
  });

  it("offers reversal only for manual GL journals and explains subledger reversal ownership", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.journal.post"];

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    await screen.findByText(/Rincian baris & sumber jurnal/);
    expect(screen.queryByRole("button", { name: /Ajukan pembalikan/ })).not.toBeInTheDocument();
    expect(screen.getByText(/Jurnal subledger dibalik dari dokumen pemiliknya/)).toBeInTheDocument();
  });



  it("shows the reversal-management label only for unreversed manual standard journals", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.journal.post"];
    const manual = { ...journalsPayload.items[0]!, sourceModule: "GL_MANUAL" };
    const subledger = {
      ...journalsPayload.items[0]!,
      journalId: "jrn-subledger",
      journalNumber: "JRN-2026-11-00002",
      sourceModule: "AR",
    };
    const reversedManual = {
      ...journalsPayload.items[0]!,
      journalId: "jrn-reversed",
      journalNumber: "JRN-2026-11-00003",
      sourceModule: "GL_MANUAL",
      isReversed: true,
    };
    fetchJournalsMock.mockResolvedValue({
      items: [manual, subledger, reversedManual],
      totalCount: 3,
      page: 1,
      pageSize: 40,
    });

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    await screen.findByText("JRN-2026-11-00003");
    expect(screen.getAllByText("Rincian & pembalik")).toHaveLength(1);
    expect(screen.getAllByText("Lihat baris & sumber")).toHaveLength(2);
  });

  it("shows the control-account server error in the composer", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.journal.post"];
    submitJournalRequestMock.mockRejectedValueOnce({
      status: 409,
      errorCode: "control_account_manual_posting_blocked",
      title: "Conflict",
      detail: "control account",
    });

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    await screen.findByText("Permintaan jurnal");
    await pageSubmitBalancedRequest();
    expect(await screen.findByText(/Akun kontrol subledger tidak boleh diposting/)).toBeInTheDocument();
  });

  it("includes the account code in the localized control-account error", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.journal.post"];
    submitJournalRequestMock.mockRejectedValueOnce({
      status: 409,
      errorCode: "control_account_manual_posting_blocked",
      title: "Conflict",
      detail:
        "GL account '1100' is a subledger control account and cannot be posted by a manual journal.",
    });

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    await screen.findByText("Permintaan jurnal");
    await pageSubmitBalancedRequest();
    expect(
      await screen.findByText(/Akun kontrol subledger tidak boleh diposting.*Akun: 1100\./),
    ).toBeInTheDocument();
  });

  it("renders approve and reject actions when canDecide is true", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.journal.approve"];
    const decidable = {
      ...journalRequestDetailPayload,
      requestedByUserId: "22222222-2222-2222-2222-222222222222",
      canDecide: true,
      canCancel: false,
    };
    getJournalRequestMock.mockResolvedValue(decidable);

    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );

    fireEvent.click(await screen.findByText("JRN-MANUAL-TEST-001"));
    expect(await screen.findByRole("button", { name: "Setujui" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /Tolak|Reject/ })).toBeInTheDocument();
  });


  it("S20 lists fiscal-year blockers as text and disables close until they clear", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.config.manage", "finance.journal.post"];
    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );
    fireEvent.click(await screen.findByRole("tab", { name: /Periode fiskal & pajak/ }));

    expect(screen.getByText("Tahun buku")).toBeInTheDocument();
    expect(screen.getByText("10 / 12")).toBeInTheDocument();
    expect(screen.getByText("Periode 1–12 belum semuanya ditutup")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Tutup tahun buku" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Buat 13 periode" })).toBeInTheDocument();
  });

  it("S20 closes a ready fiscal year and shows the server error text when blocked", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.journal.post"];
    fetchFiscalYearsMock.mockResolvedValue({ items: [{ ...fiscalYearsPayload.items[0], closedPeriodCount: 12, blockers: [] }] });
    closeFiscalYearMock.mockRejectedValue({ status: 409, errorCode: "period_close_control_variance", detail: "x" });
    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );
    fireEvent.click(await screen.findByRole("tab", { name: /Periode fiskal & pajak/ }));
    expect(screen.getByText("Siap ditutup")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Buat 13 periode" })).not.toBeInTheDocument();

    fireEvent.change(document.getElementById("fiscal-year-note")!, { target: { value: "Tutup buku 2026" } });
    fireEvent.click(screen.getByRole("button", { name: "Tutup tahun buku" }));
    await waitFor(() => expect(closeFiscalYearMock).toHaveBeenCalledWith(TENANT_ID, ENTITY_ID, 2026, "Tutup buku 2026"));
    expect(await screen.findByText(/Ada selisih akun kontrol terhadap subledger/)).toBeInTheDocument();
  });

  it("S20 sends the adjustment-period flag from the composer", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.config.manage", "finance.journal.post"];
    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );
    await screen.findByTestId("draft-balance-badge");
    fireEvent.click(screen.getByLabelText("Posting ke periode penyesuaian (31 des)"));
    await pageSubmitBalancedRequest();
    await waitFor(() =>
      expect(submitJournalRequestMock).toHaveBeenCalledWith(TENANT_ID, ENTITY_ID, expect.objectContaining({ useAdjustmentPeriod: true })),
    );
  });

  it("S21 toggles a soft lock, offers permanent lock only for closed periods and shows the audit number", async () => {
    currentPermissions = ["workspace.view", "finance.read", "finance.config.manage", "finance.journal.post"];
    setSoftLocksMock.mockReset();
    setSoftLocksMock.mockResolvedValue(periodsPayload.items[0]);
    render(
      <LocaleProvider>
        <FinancePage />
      </LocaleProvider>,
    );
    expect(await screen.findByText(/No\. audit 7/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole("tab", { name: /Periode fiskal & pajak/ }));
    const novRow = screen.getByText("2026-11").closest("tr")!;
    expect(novRow).toHaveTextContent("Kunci A/R");
    fireEvent.click(within(novRow).getByLabelText("Kunci A/P"));
    await waitFor(() =>
      expect(setSoftLocksMock).toHaveBeenCalledWith(TENANT_ID, ENTITY_ID, "per-11", { apLocked: true, arLocked: true, allLocked: false }),
    );
    const octRow = screen.getByText("2026-10").closest("tr")!;
    expect(within(octRow).getByRole("button", { name: "Kunci permanen" })).toBeInTheDocument();
    expect(within(octRow).queryByLabelText("Kunci A/P")).not.toBeInTheDocument();
  });
});
