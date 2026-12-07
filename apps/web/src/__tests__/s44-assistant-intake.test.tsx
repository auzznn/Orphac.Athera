import React from "react";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import { AskAtheraProvider } from "@/components/assistant/AskAtheraProvider";
import { AskAtheraButton } from "@/components/assistant/AskAtheraButton";
import { AskAtheraPanel } from "@/components/assistant/AskAtheraPanel";
import { SessionUserContext } from "@/components/sessionUser";
import SalesOrdersPage from "@/app/(shell)/w/[tenantId]/[entityId]/sales-orders/page";

const TENANT_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const ENTITY_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const PROPOSAL_ID = "dddddddd-dddd-dddd-dddd-dddddddddddd";
const ATTACHMENT_ID = "ffffffff-ffff-ffff-ffff-ffffffffffff";

const sessionUser = {
  userId: "11111111-1111-1111-1111-111111111105",
  email: "dewi.lestari@demo.athera.local",
  displayName: "Dewi Lestari",
  preferredLocale: "en-US",
  lastSignedInAtUtc: null,
  workspaceAccessStatus: "ACTIVE_WORKSPACES",
  authorizedWorkspaceCount: 1,
  mfaEnabled: false,
  isOperator: false,
};


// jsdom has no scrollIntoView, but the sales-order review schedules it.
Element.prototype.scrollIntoView = vi.fn();

const apiMock = vi.hoisted(() => ({
  status: vi.fn(),
  startRun: vi.fn(),
  thread: vi.fn(),
  uploadAttachment: vi.fn(),
  proposal: vi.fn(),
  confirmProposal: vi.fn(),
  dismissProposal: vi.fn(),
  attachmentContentUrl: (id: string) => `/api/w/x/assistant/attachments/${id}/content`,
}));

vi.mock("@/lib/api/assistant", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/assistant")>("@/lib/api/assistant");
  return { ...actual, assistantApi: () => apiMock };
});

vi.mock("@/components/AppShell", () => ({
  useSessionUser: () => ({
    userId: "u1",
    email: "dewi.lestari@demo.athera.local",
    displayName: "Dewi Lestari",
    preferredLocale: "en-US",
    lastSignedInAtUtc: "",
    workspaceAccessStatus: "ACTIVE_WORKSPACES",
    authorizedWorkspaceCount: 1,
    mfaEnabled: false,
  isOperator: false,
  }),
}));

const workspaceMock = vi.hoisted(() => vi.fn());
const createSalesOrderMock = vi.hoisted(() => vi.fn());

vi.mock("@/lib/api/client", () => ({
  ApiProblemError: class ApiProblemError extends Error {
    status: number;
    detail: string;
    errorCode?: string;
    constructor(status: number, detail: string, errorCode?: string) {
      super(detail);
      this.status = status;
      this.detail = detail;
      this.errorCode = errorCode;
    }
  },
  ensureCsrfToken: vi.fn(async () => "csrf"),
  fetchEntityWorkspaceDetail: () => workspaceMock(),
  fetchSalesOrdersReferenceData: async () => refDataPayload,
  fetchSalesOrders: async () => ({ items: [] }),
  fetchSalesOrderDetail: vi.fn(),
  createSalesOrder: (...args: unknown[]) => createSalesOrderMock(...(args as [])),
  updateSalesOrderRevision: vi.fn(),
  createSalesOrderAmendment: vi.fn(),
  submitSalesOrderRevision: vi.fn(),
  decideSalesOrderRevision: vi.fn(),
  cancelSalesOrder: vi.fn(),
  closeSalesOrder: vi.fn(),
}));

const searchState = vi.hoisted(() => ({ query: "" }));
const mockRouter = vi.hoisted(() => ({ replace: vi.fn(), refresh: vi.fn(), push: vi.fn() }));

vi.mock("@/components/sales/SalesOrderDetailSheet", () => ({
  SalesOrderDetailSheet: () => null,
  SalesStatusBadge: () => null,
}));

vi.mock("next/navigation", () => ({
  useRouter: () => mockRouter,
  useParams: () => ({ tenantId: TENANT_ID, entityId: ENTITY_ID }),
  useSearchParams: () => new URLSearchParams(searchState.query),
}));

const refDataPayload = {
  customers: [
    {
      partnerId: "cust-1",
      partnerCode: "PT-CUST-001",
      legalName: "PT Graha Ritel Nusantara",
      displayName: "Graha Ritel Nusantara",
      taxRegistrationNpwp: null,
      taxPkpStatus: "PKP",
      defaultPaymentTermsDays: 14,
      entityScopeMode: "ALL_ENTITIES",
    },
  ],
  items: [
    {
      itemId: "itm-valve",
      itemCode: "ITM-S09-VALVE-01",
      name: "Katup Industri PN16 50mm",
      itemKind: "STOCKED_GOOD",
      baseUomId: "uom-pcs",
      baseUomCode: "PCS",
      defaultSalesUomId: "uom-pcs",
      allowedUoms: [{ uomId: "uom-pcs", uomCode: "PCS", name: "Pieces", factorToBase: 1, precisionScale: 0 }],
      stockAvailability: null,
    },
    {
      itemId: "itm-seal",
      itemCode: "ITM-S10-SEAL-01",
      name: "Seal Silikon Hidrolik Industrial",
      itemKind: "STOCKED_GOOD",
      baseUomId: "uom-pcs",
      baseUomCode: "PCS",
      defaultSalesUomId: "uom-pcs",
      allowedUoms: [{ uomId: "uom-pcs", uomCode: "PCS", name: "Pieces", factorToBase: 1, precisionScale: 0 }],
      stockAvailability: null,
    },
    {
      itemId: "itm-carton",
      itemCode: "ITM-PKG-001",
      name: "Karton Lipat Polos 40x30x25 cm",
      itemKind: "STOCKED_GOOD",
      baseUomId: "uom-box",
      baseUomCode: "BOX",
      defaultSalesUomId: "uom-box",
      allowedUoms: [{ uomId: "uom-box", uomCode: "BOX", name: "Box", factorToBase: 1, precisionScale: 0 }],
      stockAvailability: null,
    },
  ],
  outputTaxCodes: [
    {
      taxCodeId: "tax-ppn-out-11",
      code: "PPN-OUT-11",
      name: "PPN keluaran 11%",
      taxFamily: "PPN",
      direction: "OUTPUT",
      treatmentClass: "STANDARD",
      nominalRatePercent: 11,
      taxableBaseRatioNumerator: 1,
      taxableBaseRatioDenominator: 1,
      requiresCounterpartyNpwp: false,
      effectiveFrom: "2025-01-01",
      effectiveTo: null,
      reviewStatus: "UNREVIEWED_CONFIGURABLE",
    },
  ],
  od09Notice: "",
  od02Notice: "",
};

const proposalPayload = {
  kind: "SALES_ORDER_DRAFT",
  source: { attachmentId: ATTACHMENT_ID, fileName: "customer-po.pdf", pages: 1, methods: ["text"] },
  document: {
    buyerName: "PT Graha Ritel Nusantara",
    supplierName: "PT Nusantara Distribusi Jakarta",
    poNumber: "GRN/PO/2026/1207",
    poDate: "5 Desember 2026",
    requestedDeliveryDate: "19 Desember 2026",
    paymentTerms: "30 hari setelah faktur",
    deliveryAddress: "Gudang Distribusi Bekasi Timur Blok C-12",
    currency: "Rp",
    notes: "Mohon dikirim dalam satu kali pengiriman.",
    subtotal: "6.240.000",
    taxAmount: "686.400",
    total: "6.926.400",
  },
  draft: {
    customerPartnerId: "cust-1",
    customerCandidates: [],
    customerReference: "GRN/PO/2026/1207",
    requestedDeliveryDate: "2026-12-19",
    deliveryAddress: "Gudang Distribusi Bekasi Timur Blok C-12",
    paymentTermsDays: 30,
    notes: "Mohon dikirim dalam satu kali pengiriman.",
    lines: [
      {
        printed: { lineNumber: "1", itemCode: "ITM-S09-VALVE-01", description: "Katup Industri PN16 50mm", quantity: "12", unit: "PCS", unitPrice: "95.000", amount: "1.140.000" },
        itemId: "itm-valve",
        itemCandidates: [],
        matchedBy: "code",
        orderedUomId: "uom-pcs",
        orderedQuantity: "12",
        unitPrice: "95000",
        flags: [],
      },
      {
        printed: { lineNumber: "2", itemCode: null, description: "Seal silikon hidrolik industrial", quantity: "40", unit: "PCS", unitPrice: "82.500", amount: "3.300.000" },
        itemId: "itm-seal",
        itemCandidates: [],
        matchedBy: "description",
        orderedUomId: "uom-pcs",
        orderedQuantity: "40",
        unitPrice: "82500",
        flags: ["matched_by_description"],
      },
      {
        printed: { lineNumber: "3", itemCode: null, description: "Mystery part", quantity: "12.5000", unit: "PCS", unitPrice: "10", amount: "125" },
        itemId: null,
        itemCandidates: [
          { itemId: "itm-valve", itemCode: "ITM-S09-VALVE-01", name: "Katup Industri PN16 50mm" },
          { itemId: "itm-carton", itemCode: "ITM-PKG-001", name: "Karton Lipat Polos 40x30x25 cm" },
        ],
        matchedBy: null,
        orderedUomId: null,
        orderedQuantity: "12.5000",
        unitPrice: "10",
        flags: ["item_unresolved"],
      },
    ],
  },
  warnings: ["customer_unresolved"],
};

const proposalDetail = {
  proposalId: PROPOSAL_ID,
  kind: "SALES_ORDER_DRAFT",
  status: "PENDING",
  attachmentId: ATTACHMENT_ID,
  fileName: "customer-po.pdf",
  proposed: proposalPayload,
  resultRecordType: null,
  resultRecordId: null,
  resultRecordNumber: null,
  createdAtUtc: "2026-12-05T00:00:00Z",
  decidedAtUtc: null,
};

function PanelHarness({ permissions = ["sales.manage"] }: { permissions?: string[] }) {
  return (
    <LocaleProvider>
      <SessionUserContext.Provider value={sessionUser}>
        <AskAtheraProvider tenantId={TENANT_ID} entityId={ENTITY_ID} entityName="PT NDJ" permissions={permissions}>
          <AskAtheraButton />
          <AskAtheraPanel />
        </AskAtheraProvider>
      </SessionUserContext.Provider>
    </LocaleProvider>
  );
}

async function openPanel(permissions?: string[]) {
  render(<PanelHarness permissions={permissions} />);
  const button = await screen.findByRole("button", { name: "Ask Athera" });
  fireEvent.click(button);
}

function pdfFile(name = "po.pdf", size = 1024, type = "application/pdf") {
  const file = new File(["%PDF-1.4"], name, { type });
  Object.defineProperty(file, "size", { value: size });
  return file;
}

beforeEach(() => {
  vi.clearAllMocks();
  window.sessionStorage.clear();
  window.localStorage.setItem("athera.locale", "en-US");
  searchState.query = "";
  Object.defineProperty(window, "matchMedia", {
    writable: true,
    value: vi.fn().mockImplementation(() => ({ matches: false, addEventListener: vi.fn(), removeEventListener: vi.fn() })),
  });
  apiMock.status.mockResolvedValue({ enabled: true, canUse: true });
  apiMock.uploadAttachment.mockResolvedValue({ attachmentId: ATTACHMENT_ID });
  apiMock.proposal.mockResolvedValue(proposalDetail);
  workspaceMock.mockResolvedValue({
    tenant: { tenantId: TENANT_ID, name: "Demo" },
    entity: {
      legalEntityId: ENTITY_ID,
      name: "PT NDJ",
      functionalCurrencyCode: "IDR",
      permissions: ["sales.manage"],
      country: "ID",
      baseCurrencyCode: "IDR",
    },
    effectivePermissions: ["workspace.view", "sales.read", "sales.manage"],
    navigationCapabilities: [],
    serverTimestampUtc: "2026-12-05T00:00:00Z",
  });
});

describe("S44 composer attach", () => {
  it("hides the attach control without sales.manage", async () => {
    await openPanel([]);
    await screen.findByLabelText("Your question");
    expect(screen.queryByRole("button", { name: "Attach a purchase order (PDF)" })).not.toBeInTheDocument();
  });

  it("shows the attach control with sales.manage and rejects non-PDF and oversize files", async () => {
    await openPanel();
    const attach = await screen.findByRole("button", { name: "Attach a purchase order (PDF)" });
    expect(attach).toBeInTheDocument();
    const input = document.querySelector('input[type="file"]') as HTMLInputElement;
    fireEvent.change(input, { target: { files: [pdfFile("doc.txt", 100, "text/plain")] } });
    expect(await screen.findByText("Only PDF files can be attached.")).toBeInTheDocument();
    expect(apiMock.uploadAttachment).not.toHaveBeenCalled();
    fireEvent.change(input, { target: { files: [pdfFile("big.pdf", 6 * 1024 * 1024)] } });
    expect(await screen.findByText("The file is larger than 5 MB.")).toBeInTheDocument();
    expect(apiMock.uploadAttachment).not.toHaveBeenCalled();
  });

  it("uploads then starts the run with the attachment id", async () => {
    apiMock.startRun.mockResolvedValue({
      runId: "r1",
      threadId: "t1",
      answer: "I read the purchase order.",
      citations: [],
      proposal: null,
    });
    await openPanel();
    const input = document.querySelector('input[type="file"]') as HTMLInputElement;
    fireEvent.change(input, { target: { files: [pdfFile()] } });
    expect(await screen.findByText("po.pdf")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Send question" }));
    await waitFor(() => expect(apiMock.uploadAttachment).toHaveBeenCalled());
    await waitFor(() =>
      expect(apiMock.startRun).toHaveBeenCalledWith(expect.objectContaining({ attachmentId: ATTACHMENT_ID }), expect.any(Object)),
    );
    expect(await screen.findByText("po.pdf")).toBeInTheDocument();
  });
});

describe("S44 draft card", () => {
  const summary = {
    proposalId: PROPOSAL_ID,
    kind: "SALES_ORDER_DRAFT",
    status: "PENDING",
    customerReference: "GRN/PO/2026/1207",
    customerName: "PT Graha Ritel Nusantara",
    lineCount: 3,
    attentionCount: 1,
    resultRecordNumber: null as string | null,
  };

  async function renderTurnWithProposal(proposal: typeof summary) {
    apiMock.startRun.mockResolvedValue({
      runId: "r1",
      threadId: "t1",
      answer: "I read the purchase order.",
      citations: [],
      proposal,
    });
    await openPanel();
    const composer = await screen.findByLabelText("Your question");
    fireEvent.change(composer, { target: { value: "hello" } });
    fireEvent.keyDown(composer, { key: "Enter" });
    await screen.findByText("I read the purchase order.");
  }

  it("renders the PENDING card and dismisses it", async () => {
    apiMock.dismissProposal.mockResolvedValue({});
    await renderTurnWithProposal(summary);
    expect(screen.getByText("Draft sales order")).toBeInTheDocument();
    expect(screen.getByText("3 lines · 1 to check")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Review draft" })).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Dismiss" }));
    await waitFor(() => expect(apiMock.dismissProposal).toHaveBeenCalledWith(PROPOSAL_ID));
    expect(await screen.findByText("Dismissed")).toBeInTheDocument();
  });

  it("renders CONFIRMED as a saved line linking to the order", async () => {
    apiMock.proposal.mockResolvedValue({ ...proposalDetail, status: "CONFIRMED", resultRecordId: "so-99", resultRecordNumber: "SO-DRF-X" });
    await renderTurnWithProposal({ ...summary, status: "CONFIRMED", resultRecordNumber: "SO-DRF-X" });
    const link = await screen.findByRole("link", { name: "Saved as SO-DRF-X" });
    expect(link).toHaveAttribute("href", expect.stringContaining("sales-orders?open=so-99"));
  });
});

describe("S44 review prefill", () => {
  async function renderPage(query = `assistantProposal=${PROPOSAL_ID}`) {
    searchState.query = query;
    render(
      <LocaleProvider>
        <SalesOrdersPage />
      </LocaleProvider>,
    );
    await waitFor(() => expect(apiMock.proposal).toHaveBeenCalledWith(PROPOSAL_ID));
  }

  it("prefills the form, shows notice, warnings, flags, candidates and no tax", async () => {
    await renderPage();
    expect(await screen.findByText(/Prepared by Ask Athera from customer-po.pdf/)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Open the customer's document" })).toHaveAttribute(
      "href",
      expect.stringContaining(`/assistant/attachments/${ATTACHMENT_ID}/content`),
    );
    expect(screen.getByText("The customer could not be matched. Choose the customer.")).toBeInTheDocument();
    expect(screen.getByText("As printed on the document")).toBeInTheDocument();
    expect(screen.getByText("GRN/PO/2026/1207")).toBeInTheDocument();

    expect((document.getElementById("so-ed-customer") as HTMLSelectElement).value).toBe("cust-1");
    expect((document.getElementById("so-ed-cust-ref") as HTMLInputElement).value).toBe("GRN/PO/2026/1207");
    expect((document.getElementById("so-ed-req-date") as HTMLInputElement).value).toBe("2026-12-19");
    expect((document.getElementById("so-ed-terms") as HTMLInputElement).value).toBe("30");
    expect((document.getElementById("so-ed-address") as HTMLInputElement).value).toBe("Gudang Distribusi Bekasi Timur Blok C-12");

    expect((document.getElementById("so-line-item-0") as HTMLSelectElement).value).toBe("itm-valve");
    expect((document.getElementById("so-line-qty-0") as HTMLInputElement).value).toBe("12");
    expect((document.getElementById("so-line-price-0") as HTMLInputElement).value).toBe("95000");
    expect((document.getElementById("so-line-item-1") as HTMLSelectElement).value).toBe("itm-seal");
    expect((document.getElementById("so-line-price-1") as HTMLInputElement).value).toBe("82500");
    expect((document.getElementById("so-line-item-2") as HTMLSelectElement).value).toBe("");
    expect((document.getElementById("so-line-qty-2") as HTMLInputElement).value).toBe("12.5000");
    expect((document.getElementById("so-line-tax-0") as HTMLSelectElement).value).toBe("");

    const flagRow = screen.getByText(/Matched by description, not by code/).closest("p");
    expect(flagRow).toBeInTheDocument();
    expect(flagRow?.querySelector("svg.lucide-circle-alert, svg")).not.toBeNull();
    expect(flagRow?.className).toContain("text-warn");
    expect(screen.getByText(/Item not matched/)).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: /ITM-PKG-001/ }));
    expect((document.getElementById("so-line-item-2") as HTMLSelectElement).value).toBe("itm-carton");
    expect((document.getElementById("so-line-uom-2") as HTMLSelectElement).value).toBe("uom-box");
  });

  it("saves via confirmProposal instead of create", async () => {
    const savedOrder = { salesOrderId: "so-new", draftCode: "SO-DRF-NEW", soNumber: null, status: "DRAFT" };
    apiMock.confirmProposal.mockResolvedValue(savedOrder);
    await renderPage();
    await screen.findByText(/Prepared by Ask Athera/);
    fireEvent.click(document.getElementById("so-save-draft-btn") as HTMLButtonElement);
    await waitFor(() =>
      expect(apiMock.confirmProposal).toHaveBeenCalledWith(
        PROPOSAL_ID,
        expect.objectContaining({
          customerPartnerId: "cust-1",
          paymentTermsDays: 30,
          customerReference: "GRN/PO/2026/1207",
          lines: expect.arrayContaining([
            expect.objectContaining({ itemId: "itm-valve", orderedQuantity: 12, unitPrice: 95000 }),
          ]),
        }),
      ),
    );
    expect(createSalesOrderMock).not.toHaveBeenCalled();
    await waitFor(() => expect(mockRouter.replace).toHaveBeenCalledWith(`/w/${TENANT_ID}/${ENTITY_ID}/sales-orders`));
  });

  it("409 already decided shows the notice and leaves the form", async () => {
    const err = new Error("conflict") as Error & { status: number; errorCode: string };
    err.status = 409;
    err.errorCode = "assistant_proposal_already_decided";
    apiMock.confirmProposal.mockRejectedValue(err);
    apiMock.proposal
      .mockResolvedValueOnce(proposalDetail)
      .mockResolvedValue({ ...proposalDetail, status: "CONFIRMED", resultRecordId: "so-9", resultRecordNumber: "SO-DRF-9" });
    await renderPage();
    await screen.findByText(/Prepared by Ask Athera/);
    fireEvent.click(document.getElementById("so-save-draft-btn") as HTMLButtonElement);
    expect(await screen.findByText(/already saved as SO-DRF-9/)).toBeInTheDocument();
    expect(document.getElementById("so-ed-cust-ref")).toBeInTheDocument();
    expect(createSalesOrderMock).not.toHaveBeenCalled();
  });

  it("non-PENDING proposal shows the notice and does not open the form", async () => {
    apiMock.proposal.mockResolvedValue({ ...proposalDetail, status: "DISMISSED" });
    await renderPage();
    expect(await screen.findByText("This draft was dismissed.")).toBeInTheDocument();
    expect(document.getElementById("so-ed-customer")).not.toBeInTheDocument();
  });
});
