import React from "react";
import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import PaymentsPage from "@/app/(shell)/w/[tenantId]/[entityId]/payments/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import type {
  BankPaymentMatchDto,
  CurrentUserResponse,
  EntityWorkspaceDetailResponse,
  PaymentsOverviewResponse,
  SupplierPaymentDetailResponse,
} from "@/lib/api/client";

const TENANT_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const ENTITY_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";

const mockRouter = { replace: vi.fn(), refresh: vi.fn(), push: vi.fn() };
const mockParams = { tenantId: TENANT_ID, entityId: ENTITY_ID };

let mockUser: CurrentUserResponse = {
  userId: "11111111-1111-1111-1111-111111111104",
  email: "siti.rahayu@demo.athera.local",
  displayName: "Siti Rahayu (AP Clerk)",
  preferredLocale: "id-ID",
  lastSignedInAtUtc: "2026-11-15T01:00:00Z",
  workspaceAccessStatus: "ACTIVE",
  authorizedWorkspaceCount: 1,
  mfaEnabled: false,
  isOperator: false,
};

let activePermissions = [
  "workspace.view",
  "ap.read",
  "ap.manage",
  "finance.read",
];

const overviewMock = vi.fn();
const detailMock = vi.fn();
const createProposalMock = vi.fn();
const simulateFileMock = vi.fn();
const releaseMock = vi.fn();
const reconcileMock = vi.fn();
const reverseMatchMock = vi.fn();
const eligiblePaymentsMock = vi.fn();
const saveCsvProfileMock = vi.fn();
const loadRulesMock = vi.fn();
const proposeRulesMock = vi.fn();
const loadEntriesMock = vi.fn();
const closeStatementMock = vi.fn();

const overviewFixture: PaymentsOverviewResponse = {
  od06PolicyNotice: "OD-06 safe defaults active",
  bankAccounts: [
    {
      bankAccountId: "bank-1",
      accountCode: "BCA-IDR-001",
      bankName: "PT Bank Central Asia Tbk",
      branchName: "KCU Sudirman",
      accountNumber: "035-9988-771",
      accountHolderName: "PT Nusantara Distribusi Jakarta",
      currencyCode: "IDR",
      glAccountId: "gl-1110",
      glAccountCode: "1110",
      glAccountName: "Kas & bank Operasional",
      clearingGlAccountId: "gl-1120",
      clearingGlAccountCode: "1120",
      clearingGlAccountName: "Kliring Pembayaran Keluar",
      status: "ACTIVE",
    },
  ],
  cashAndClearingAccounts: [
    { accountId: "gl-1110", accountCode: "1110", accountName: "Kas & bank Operasional", accountCategory: "CASH_BANK" },
    { accountId: "gl-1120", accountCode: "1120", accountName: "Kliring Keluar", accountCategory: "BANK_OUTBOUND_CLEARING" },
  ],
  openPayables: [
    {
      payableItemId: "payb-1",
      payableNumber: "PAYB-2026-00010",
      supplierBillId: "bill-1",
      billNumber: "BILL-2026-00010",
      supplierCode: "PT-SUP-001",
      supplierLegalName: "PT Sumber Makmur Kemasan",
      supplierInvoiceNumber: "INV-JKT-S11-01",
      glJournalId: "jrn-bill-1",
      glJournalNumber: "JRN-2026-00010",
      postingDate: "2026-11-12",
      dueDate: "2026-12-12",
      currencyCode: "IDR",
      grossBillAmount: 1110000,
      withholdingTaxAmount: 0,
      netPayableAmount: 1110000,
      paidAmount: 0,
      creditedAmount: 0,
      remainingOpenAmount: 1110000,
      status: "OPEN",
      paymentBlockStatus: "NONE",
      paymentBlockReason: null,
    },
  ],
  payments: [
    {
      supplierPaymentId: "pay-prop-1",
      draftCode: "PAY-DRF-2026-00001",
      paymentNumber: null,
      bankAccountId: "bank-1",
      bankAccountCode: "BCA-IDR-001",
      bankName: "PT Bank Central Asia Tbk",
      supplierPartnerId: "sup-1",
      supplierCode: "PT-SUP-001",
      supplierLegalName: "PT Sumber Makmur Kemasan",
      beneficiaryBankName: "PT Bank Mandiri Tbk",
      beneficiaryAccountNumber: "122-000-4455",
      beneficiaryAccountHolder: "PT Sumber Makmur Kemasan",
      currencyCode: "IDR",
      paymentMethod: "BANK_TRANSFER_IDR",
      paymentDate: "2026-11-15",
      totalAllocatedAmount: 1110000,
      reconciledAmount: 0,
      remainingClearingAmount: 0,
      status: "PENDING_RELEASE",
      simulatedInstructionCount: 1,
      latestInstructionId: "inst-1",
      latestInstructionCode: "PIN-2026-00001",
      releaseReference: null,
      releaseJournalId: null,
      releaseJournalNumber: null,
      rejectionReversalJournalId: null,
      rejectionReversalJournalNumber: null,
      rejectionReason: null,
      notes: "Siap rilis empat mata",
      preparedByEmail: "siti.rahayu@demo.athera.local",
      submittedByEmail: "siti.rahayu@demo.athera.local",
      releasedByEmail: null,
      createdAtUtc: "2026-11-15T02:00:00Z",
      updatedAtUtc: "2026-11-15T02:05:00Z",
    },
    {
      supplierPaymentId: "pay-rel-1",
      draftCode: "PAY-DRF-2026-00002",
      paymentNumber: "PAY-2026-00001",
      bankAccountId: "bank-1",
      bankAccountCode: "BCA-IDR-001",
      bankName: "PT Bank Central Asia Tbk",
      supplierPartnerId: "sup-1",
      supplierCode: "PT-SUP-001",
      supplierLegalName: "PT Sumber Makmur Kemasan",
      beneficiaryBankName: "PT Bank Mandiri Tbk",
      beneficiaryAccountNumber: "122-000-4455",
      beneficiaryAccountHolder: "PT Sumber Makmur Kemasan",
      currencyCode: "IDR",
      paymentMethod: "BANK_TRANSFER_IDR",
      paymentDate: "2026-11-15",
      totalAllocatedAmount: 2220000,
      reconciledAmount: 0,
      remainingClearingAmount: 2220000,
      status: "RELEASED",
      simulatedInstructionCount: 1,
      latestInstructionId: "inst-2",
      latestInstructionCode: "PIN-2026-00002",
      releaseReference: "BCA-BATCH-20261115-01",
      releaseJournalId: "jrn-rel-1",
      releaseJournalNumber: "JRN-2026-00021",
      rejectionReversalJournalId: null,
      rejectionReversalJournalNumber: null,
      rejectionReason: null,
      notes: "Kliring terbuka",
      preparedByEmail: "siti.rahayu@demo.athera.local",
      submittedByEmail: "siti.rahayu@demo.athera.local",
      releasedByEmail: "budi.santoso@demo.athera.local",
      createdAtUtc: "2026-11-15T02:00:00Z",
      updatedAtUtc: "2026-11-15T02:10:00Z",
    },
  ],
  bankStatements: [
    {
      bankStatementId: "stmt-1",
      statementNumber: "BST-2026-00001",
      bankAccountId: "bank-1",
      bankAccountCode: "BCA-IDR-001",
      statementReference: "BCA-STMT-2026-11-15",
      statementDate: "2026-11-15",
      currencyCode: "IDR",
      openingBalance: 500000000,
      closingBalance: 497780000,
      totalDebitAmount: 2220000,
      totalCreditAmount: 0,
      lineCount: 1,
      sourceFormat: "CSV_UPLOAD",
      importedByEmail: "budi.santoso@demo.athera.local",
      importedAtUtc: "2026-11-15T03:00:00Z",
    },
  ],
  statementLines: [
    {
      bankStatementLineId: "line-1",
      bankStatementId: "stmt-1",
      statementNumber: "BST-2026-00001",
      bankAccountId: "bank-1",
      bankAccountCode: "BCA-IDR-001",
      lineNumber: 1,
      valueDate: "2026-11-15",
      direction: "DEBIT",
      amount: 2220000,
      matchedAmount: 0,
      unmatchedAmount: 2220000,
      bankReference: "TRF-BCA-20261115-01",
      counterpartyName: "PT Sumber Makmur Kemasan",
      description: "TRANSFER KELUAR INV-JKT-S11-02",
      status: "UNMATCHED",
    },
  ],
  matches: [],
  reconciledTotal: "0",
  clearingProof: {
    glOutboundClearingCreditNetBalance: 2220000,
    subledgerOpenClearingBalance: 2220000,
    discrepancyAmount: 0,
    isReconciled: true,
    glMainOperatingBankNetBalance: 0,
  },
  serverTimestampUtc: "2026-11-15T04:00:00Z",
  hasMoreStatements: false,
  hasMoreStatementLines: false,
  hasMoreMatches: false,
};

const pendingDetailFixture: SupplierPaymentDetailResponse = {
  payment: overviewFixture.payments[0],
  allocations: [
    {
      paymentAllocationId: "alloc-1",
      lineNumber: 1,
      payableItemId: "payb-1",
      payableNumber: "PAYB-2026-00010",
      supplierBillId: "bill-1",
      supplierInvoiceNumber: "INV-JKT-S11-01",
      payableOpenBeforeAmount: 1110000,
      allocatedAmount: 1110000,
      payableRemainingAfterAmount: 1110000,
      notes: "Draft hold",
    },
  ],
  instructions: [
    {
      paymentInstructionId: "inst-1",
      instructionNumber: "PIN-2026-00001",
      formatCode: "ATH_CSV_SIM_V1",
      simulationOnly: true,
      totalAmount: 1110000,
      currencyCode: "IDR",
      payloadText: "# SIMULATED_NON_LIVE_PAYMENT_INSTRUCTION\nPIN-2026-00001,PAY-DRF-2026-00001,1110000.00",
      payloadSha256: "abc123def4567890abc123def4567890",
      generatedByEmail: "siti.rahayu@demo.athera.local",
      generatedAtUtc: "2026-11-15T02:02:00Z",
    },
  ],
  matches: [],
  idempotentReplay: false,
};

vi.mock("next/navigation", () => ({
  useRouter: () => mockRouter,
  useParams: () => mockParams,
}));

vi.mock("next/link", () => ({
  default: ({ children, href, ...props }: { children: React.ReactNode; href: string }) => (
    <a href={href} {...props}>
      {children}
    </a>
  ),
}));

vi.mock("@/components/AppShell", () => ({
  useSessionUser: () => mockUser,
}));

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return {
    ...actual,
    fetchEntityWorkspaceDetail: async (): Promise<EntityWorkspaceDetailResponse> => ({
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
        permissions: activePermissions,
      },
      effectivePermissions: activePermissions,
      navigationCapabilities: [],
      serverTimestampUtc: "2026-11-15T00:00:00Z",
    }),
    fetchPaymentsOverview: (...args: unknown[]) => overviewMock(...args),
    fetchEligibleBankPayments: (...args: unknown[]) => eligiblePaymentsMock(...args),
    fetchBankCsvProfile: async () => ({
      delimiter: ",", dateFormat: "yyyy-MM-dd", decimalSeparator: ".", dateColumn: "ValueDate",
      directionColumn: "Direction", amountColumn: "Amount", referenceColumn: "BankReference", debitValue: "DEBIT", creditValue: "CREDIT",
    }),
    saveBankCsvProfile: (...args: unknown[]) => saveCsvProfileMock(...args),
    fetchSupplierPaymentDetail: (...args: unknown[]) => detailMock(...args),
    createSupplierPaymentProposal: (...args: unknown[]) => createProposalMock(...args),
    simulateSupplierPaymentFile: (...args: unknown[]) => simulateFileMock(...args),
    submitSupplierPaymentForRelease: vi.fn(),
    releaseSupplierPayment: (...args: unknown[]) => releaseMock(...args),
    rejectReleasedSupplierPayment: vi.fn(),
    importBankStatement: vi.fn(),
    reconcileBankStatementLine: (...args: unknown[]) => reconcileMock(...args),
    reverseBankPaymentMatch: (...args: unknown[]) => reverseMatchMock(...args),
    upsertBankAccount: vi.fn(),
    bankMatchingRulesApi: () => ({ load: loadRulesMock, propose: proposeRulesMock }),
    bankEntriesApi: () => ({ load: loadEntriesMock }),
    reconcileBankStatement: (...args: unknown[]) => closeStatementMock(...args),
  };
});

describe("S11 Payments, Outbound Clearing & Bank reconciliation UI", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockUser = {
      userId: "11111111-1111-1111-1111-111111111104",
      email: "siti.rahayu@demo.athera.local",
      displayName: "Siti Rahayu (AP Clerk)",
      preferredLocale: "id-ID",
      lastSignedInAtUtc: "2026-11-15T01:00:00Z",
      workspaceAccessStatus: "ACTIVE",
      authorizedWorkspaceCount: 1,
      mfaEnabled: false,
  isOperator: false,
    };
    activePermissions = ["workspace.view", "ap.read", "ap.manage", "finance.read"];
    overviewMock.mockResolvedValue(overviewFixture);
    eligiblePaymentsMock.mockResolvedValue({ items: [overviewFixture.payments[1]], hasMore: false });
    detailMock.mockResolvedValue(pendingDetailFixture);
  });

  it("proposes reordered matching rules without allowing their maker to approve them", async () => {
    activePermissions.push("finance.config.manage", "finance.period.approve");
    const first = { direction: "DEBIT", descriptionContains: "bank", action: "PAYMENT_REFERENCE" };
    const second = { direction: "DEBIT", descriptionContains: "bank fee", action: "BANK_CHARGE" };
    loadRulesMock.mockResolvedValue({ active: { revision: 1, rules: [first, second] }, pending: null });
    proposeRulesMock.mockResolvedValue({ revision: 2, requestedByUserId: mockUser.userId, rules: [second, first] });
    render(<LocaleProvider><PaymentsPage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: "Rekening bank & bukti kliring 1120" }));
    fireEvent.click(await screen.findByRole("button", { name: "Aturan pencocokan" }));
    fireEvent.click(await screen.findByRole("button", { name: "Edit urutan aturan" }));
    fireEvent.click(screen.getAllByRole("button", { name: "Naik" })[1]);
    fireEvent.click(screen.getByRole("button", { name: "Usulkan revisi" }));
    const versionQueue = await screen.findAllByText((_, el) => (el?.textContent ?? "").replace(/\s+/g, " ").trim() === "Revisi menunggu 2");
    expect(versionQueue.length).toBeGreaterThan(0);
    expect(proposeRulesMock).toHaveBeenCalledWith([second, first]);
    expect(screen.queryByRole("button", { name: "Setujui revisi" })).not.toBeInTheDocument();
  });

  it("shows legacy optional mappings and sends an explicit blank when cleared", async () => {
    activePermissions.push("finance.config.manage");
    saveCsvProfileMock.mockImplementation(async (_tenant, _entity, _bank, profile) => profile);
    render(<LocaleProvider><PaymentsPage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: "Rekening bank & bukti kliring 1120" }));
    fireEvent.click(await screen.findByRole("button", { name: "Edit pemetaan CSV" }));
    const description = await screen.findByLabelText("Kolom deskripsi (opsional)");
    expect(description).toHaveValue("Description");
    fireEvent.change(description, { target: { value: "" } });
    fireEvent.click(screen.getByRole("button", { name: "Simpan pemetaan" }));
    expect(await screen.findByText("Pemetaan CSV disimpan.")).toBeInTheDocument();
    expect(saveCsvProfileMock).toHaveBeenCalledWith(TENANT_ID, ENTITY_ID, expect.any(String),
      expect.objectContaining({ descriptionColumn: "" }));
    expect(description).toHaveValue("");
  });

  it("shows the exact proposed amount without allowing the maker to decide", async () => {
    activePermissions.push("finance.journal.post", "finance.period.approve");
    loadEntriesMock.mockResolvedValue({ amount: "900719925474099.1001", currencyCode: "IDR", accounts: [],
      proposals: [{ proposalId: "pending", status: "PENDING", action: "BANK_CHARGE", requestedByUserId: mockUser.userId }] });
    render(<LocaleProvider><PaymentsPage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: /rekonsiliasi/i }));
    fireEvent.click(screen.getByRole("button", { name: "Biaya / bunga" }));
    expect(await screen.findByText("IDR 900719925474099.1001")).toBeVisible();
    expect(screen.queryByRole("button", { name: "Setujui dan posting" })).not.toBeInTheDocument();
  });

  it("shows frozen evidence after finalizing a statement", async () => {
    activePermissions.push("finance.period.approve");
    const reconciliation = { glAccountId: "gl", ledgerBalance: "497780000.0000", reconciledByUserId: "checker",
      reconciledAtUtc: "2026-11-15T03:00:00Z", reason: "Reviewed bank ledger" };
    closeStatementMock.mockImplementation(async () => {
      overviewMock.mockResolvedValue({ ...overviewFixture, bankStatements: [{ ...overviewFixture.bankStatements[0], reconciliation }] });
      return reconciliation;
    });
    render(<LocaleProvider><PaymentsPage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: /rekonsiliasi/i }));
    fireEvent.change(screen.getByLabelText("Alasan rekonsiliasi"), { target: { value: "Reviewed bank ledger" } });
    fireEvent.click(screen.getByRole("button", { name: "Rekonsiliasi dan bekukan" }));
    expect(await screen.findByText("Direkonsiliasi dan dibekukan")).toBeVisible();
    expect(screen.queryByRole("button", { name: "Rekonsiliasi dan bekukan" })).not.toBeInTheDocument();
  });

  it("pages statements and lines independently and keeps the selected pages on refresh", async () => {
    activePermissions.push("finance.period.approve", "finance.journal.post");
    const olderStatement = { ...overviewFixture.bankStatements[0], bankStatementId: "old-stmt", statementNumber: "OSTMT" };
    const olderLine = { ...overviewFixture.statementLines[0], bankStatementId: "old-stmt", bankStatementLineId: "old-line",
      statementNumber: "OSTMT", bankReference: "OLINE" };
    overviewMock.mockImplementation(async (_tenant, _entity, { statementPage, linePage }) => ({
      ...overviewFixture,
      bankStatements: statementPage ? [olderStatement] : overviewFixture.bankStatements,
      statementLines: linePage ? [olderLine] : overviewFixture.statementLines,
      hasMoreStatements: statementPage === 0,
      hasMoreStatementLines: linePage === 0,
    }));
    closeStatementMock.mockResolvedValue({});
    render(<LocaleProvider><PaymentsPage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: /rekonsiliasi/i }));
    const statementNav = screen.getByRole("navigation", { name: "Halaman rekening koran" });
    fireEvent.click(within(statementNav).getByRole("button", { name: "Berikutnya" }));
    expect(await within(statementNav).findByText("Halaman 2")).toBeVisible();
    expect(screen.getByText(/OSTMT/)).toBeVisible();
    expect(screen.getByText(/TRF-BCA-20261115-01/)).toBeVisible();
    const lineNav = screen.getByRole("navigation", { name: "Halaman baris rekening koran" });
    fireEvent.click(within(lineNav).getByRole("button", { name: "Berikutnya" }));
    expect(await screen.findByText(/OLINE/)).toBeVisible();
    expect(within(lineNav).getByRole("button", { name: "Berikutnya" })).toBeDisabled();
    fireEvent.change(screen.getByLabelText("Alasan rekonsiliasi"), { target: { value: "Reviewed older statement" } });
    fireEvent.click(screen.getByRole("button", { name: "Rekonsiliasi dan bekukan" }));
    await waitFor(() => {
      expect(closeStatementMock).toHaveBeenCalledWith(TENANT_ID, ENTITY_ID, "old-stmt", "Reviewed older statement");
      expect(overviewMock).toHaveBeenLastCalledWith(TENANT_ID, ENTITY_ID, { statementPage: 1, linePage: 1, matchPage: 0 });
    });
    await waitFor(() => expect(within(lineNav).getByRole("button", { name: "Sebelumnya" })).toBeEnabled());
    fireEvent.click(within(lineNav).getByRole("button", { name: "Sebelumnya" }));
    expect(await screen.findByText(/TRF-BCA-20261115-01/)).toBeVisible();
    expect(within(statementNav).getByText("Halaman 2")).toBeVisible();
  });

  it("renders clearing KPIs with 1120 reconciled proof and enforces OD-02 self-release SoD notice", async () => {
    render(
      <LocaleProvider>
        <PaymentsPage />
      </LocaleProvider>,
    );

    await waitFor(() => {
      expect(screen.getByRole("heading", { level: 1 })).toHaveTextContent(
        "Pembayaran pemasok, kliring keluar & rekonsiliasi bank",
      );
    });

    expect(screen.getByText("Kliring 1120 cocok dengan buku pembantu")).toBeInTheDocument();
    expect(screen.getByText("PAY-DRF-2026-00001")).toBeInTheDocument();

    // Expand OD-06 stages drawer
    fireEvent.click(screen.getByRole("button", { name: /Lihat tahapan kliring/ }));
    expect(screen.getByText(/1\. [Dd]raf & simulasi berkas/)).toBeInTheDocument();

    // Open PAY-DRF-2026-00001 prepared by Siti -> OD-02 blocks self-release even if ap.approve were held
    fireEvent.click(screen.getByTestId("open-payment-PAY-DRF-2026-00001"));
    await waitFor(() => {
      expect(screen.getByTestId("pay-sod-notice")).toBeInTheDocument();
    });
    expect(screen.getByText("SIMULASI · BUKAN TRANSFER LANGSUNG")).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Rilis & posting|Release & post/ })).not.toBeInTheDocument();
  });

  it("allows independent controller to release payment and reconcile debit bank line", async () => {
    mockUser = {
      ...mockUser,
      userId: "11111111-1111-1111-1111-111111111102",
      email: "budi.santoso@demo.athera.local",
      displayName: "Budi Santoso (Controller)",
    };
    activePermissions = ["workspace.view", "ap.read", "ap.approve", "ap.post", "finance.read", "finance.journal.post"];

    const releasedResponse: SupplierPaymentDetailResponse = {
      ...pendingDetailFixture,
      payment: {
        ...overviewFixture.payments[0],
        paymentNumber: "PAY-2026-00009",
        status: "RELEASED",
        remainingClearingAmount: 1110000,
        releaseReference: "BCA-PORTAL-20261115",
        releaseJournalNumber: "JRN-2026-00099",
        releasedByEmail: "budi.santoso@demo.athera.local",
      },
    };
    releaseMock.mockResolvedValueOnce(releasedResponse);

    const matchResponse: BankPaymentMatchDto = {
      bankPaymentMatchId: "match-1",
      matchNumber: "BMK-2026-00001",
      bankAccountId: "bank-1",
      bankAccountCode: "BCA-IDR-001",
      bankStatementId: "stmt-1",
      statementNumber: "BST-2026-00001",
      bankStatementLineId: "line-1",
      bankReference: "TRF-BCA-20261115-01",
      supplierPaymentId: "pay-rel-1",
      paymentDisplayNumber: "PAY-2026-00001",
      postingDate: "2026-11-15",
      matchedAmount: 2220000,
      status: "POSTED",
      clearingGlJournalId: "jrn-bmk-1",
      clearingGlJournalNumber: "JRN-2026-00100",
      reversalGlJournalId: null,
      reversalGlJournalNumber: null,
      reversalReason: null,
      matchedByEmail: "budi.santoso@demo.athera.local",
      matchedAtUtc: "2026-11-15T05:00:00Z",
      statementFrozen: false,
    };
    reconcileMock.mockResolvedValueOnce(matchResponse);

    render(
      <LocaleProvider>
        <PaymentsPage />
      </LocaleProvider>,
    );

    await waitFor(() => {
      expect(screen.getByTestId("open-payment-PAY-DRF-2026-00001")).toBeInTheDocument();
    });

    // Budi releases Siti's proposal
    fireEvent.click(screen.getByTestId("open-payment-PAY-DRF-2026-00001"));
    await waitFor(() => {
      expect(screen.getByRole("button", { name: /Rilis & posting jurnal|Release & post journal/ })).toBeInTheDocument();
    });
    const releaseRefInput = document.getElementById("pay-release-ref") as HTMLInputElement;
    fireEvent.change(releaseRefInput, { target: { value: "BCA-PORTAL-20261119-01" } });
    fireEvent.click(screen.getByRole("button", { name: /Rilis & posting jurnal|Release & post journal/ }));

    await waitFor(() => {
      expect(releaseMock).toHaveBeenCalledTimes(1);
    });

    // Switch to Bank Statements & Reconciliation tab and match TRF-BCA-20261115-01
    fireEvent.click(screen.getByRole("tab", { name: /Mutasi bank & rekonsiliasi/i }));
    await waitFor(() => {
      expect(screen.getByTestId("reconcile-line-TRF-BCA-20261115-01")).toBeInTheDocument();
    });
    fireEvent.click(screen.getByTestId("reconcile-line-TRF-BCA-20261115-01"));
    await screen.findByRole("option", { name: /PAY-2026-00001/ });
    fireEvent.click(screen.getByRole("button", { name: /Konfirmasi & posting jurnal|Confirm & post journal/ }));

    await waitFor(() => {
      expect(reconcileMock).toHaveBeenCalledTimes(1);
    });
  });

  it("searches the server and reconciles to an older payment not in the overview", async () => {
    activePermissions.push("finance.journal.post");
    eligiblePaymentsMock.mockResolvedValueOnce({ items: [], hasMore: false });
    eligiblePaymentsMock.mockResolvedValueOnce({ items: [{
      ...overviewFixture.payments[1], supplierPaymentId: "older-payment", paymentNumber: "PAY-OLD", releaseReference: "BANK-8",
    }], hasMore: false });
    reconcileMock.mockResolvedValueOnce({});
    render(<LocaleProvider><PaymentsPage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: /rekonsiliasi/i }));
    fireEvent.click(screen.getByTestId("reconcile-line-TRF-BCA-20261115-01"));
    expect(await screen.findByText("Tidak ada pembayaran yang cocok")).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText("Referensi pembayaran"), { target: { value: "BANK-8" } });
    fireEvent.change(screen.getByLabelText("Saldo kliring"), { target: { value: "2220000" } });
    fireEvent.change(screen.getByLabelText("Tanggal pembayaran"), { target: { value: "2026-11-15" } });
    fireEvent.click(screen.getByRole("button", { name: "Cari pembayaran" }));
    expect(await screen.findByRole("option", { name: /PAY-OLD/ })).toBeInTheDocument();
    expect(eligiblePaymentsMock).toHaveBeenLastCalledWith(TENANT_ID, ENTITY_ID, "line-1",
      { amount: "2220000", paymentDate: "2026-11-15", reference: "BANK-8" });
    fireEvent.click(screen.getByRole("button", { name: /Konfirmasi & posting jurnal|Confirm & post journal/ }));
    await waitFor(() => expect(reconcileMock).toHaveBeenCalledWith(TENANT_ID, ENTITY_ID,
      expect.objectContaining({ supplierPaymentId: "older-payment" })));
  });

  it("finds and reverses a backdated match outside the first 100 without leaving its page", async () => {
    activePermissions.push("finance.journal.post");
    const oldMatch = {
      bankPaymentMatchId: "old-match", matchNumber: "BMK-OLD", bankAccountId: "bank-1", bankAccountCode: "BCA-IDR-001",
      bankStatementId: "stmt-1", statementNumber: "BST-2026-00001", bankStatementLineId: "line-1", bankReference: "TRF-OLD",
      supplierPaymentId: "pay-old", paymentDisplayNumber: "PAY-OLD", postingDate: "2026-11-14", matchedAmount: 500000,
      status: "POSTED", clearingGlJournalId: "old-journal", clearingGlJournalNumber: "JRN-OLD", matchedAtUtc: "2026-11-15T05:00:00Z",
      statementFrozen: false,
    };
    const recent = Array.from({ length: 100 }, (_, index) => ({
      ...oldMatch, bankPaymentMatchId: `later-${index}`, matchNumber: `BMK-LATER-${index}`, postingDate: "2026-11-15", status: "REVERSED",
    }));
    let reversed = false;
    reverseMatchMock.mockImplementationOnce(async () => { reversed = true; });
    overviewMock.mockImplementation(async (_tenant, _entity, { matchPage }) => ({
      ...overviewFixture, hasMoreMatches: !matchPage,
      reconciledTotal: reversed ? "0" : "900719925474099.1001",
      matches: matchPage ? [{ ...oldMatch, status: reversed ? "REVERSED" : "POSTED" }] : recent,
    }));
    render(<LocaleProvider><PaymentsPage /></LocaleProvider>);
    fireEvent.click(await screen.findByRole("tab", { name: /rekonsiliasi/i }));
    const reconciledKpi = within(screen.getByText("Mutasi kas 1110 terekonsiliasi").parentElement!);
    expect(reconciledKpi.getByText("Rp 900.719.925.474.099,1001")).toBeVisible();
    expect(screen.queryByText("BMK-OLD")).not.toBeInTheDocument();
    const navigation = screen.getByRole("navigation", { name: "Halaman pencocokan bank" });
    fireEvent.click(within(navigation).getByRole("button", { name: "Berikutnya" }));
    expect(await screen.findByText("BMK-OLD")).toBeVisible();
    expect(reconciledKpi.getByText("Rp 900.719.925.474.099,1001")).toBeVisible();
    const reverse = document.getElementById("pay-reverse-match-BMK-OLD")!;
    fireEvent.click(reverse);
    await waitFor(() => expect(reverse).not.toBeInTheDocument());
    expect(reverseMatchMock).toHaveBeenCalledWith(TENANT_ID, ENTITY_ID, "old-match",
      expect.objectContaining({ reversalPostingDate: expect.any(String), reason: expect.any(String) }));
    expect(overviewMock).toHaveBeenLastCalledWith(TENANT_ID, ENTITY_ID, { statementPage: 0, linePage: 0, matchPage: 1 });
    expect(within(navigation).getByText("Halaman 2")).toBeVisible();
    expect(screen.getByText("BMK-OLD")).toBeVisible();
    expect(reconciledKpi.getByText("Rp 0")).toBeVisible();
  });

  it("shows read-only banner and hides mutating actions when actor holds only ap.read", async () => {
    activePermissions = ["workspace.view", "ap.read", "finance.read"];

    render(
      <LocaleProvider>
        <PaymentsPage />
      </LocaleProvider>,
    );

    await waitFor(() => {
      expect(screen.getByText(/Mode hanya-baca/)).toBeInTheDocument();
    });
    expect(screen.queryByRole("button", { name: /Buat usulan pembayaran/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /Impor mutasi CSV/ })).not.toBeInTheDocument();
  });
});
