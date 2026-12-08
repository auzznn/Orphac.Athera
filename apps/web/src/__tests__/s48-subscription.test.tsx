import React from "react";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi, beforeEach, beforeAll } from "vitest";
import OperatorPartnerDetailPage from "@/app/(operator)/operator/partners/[tenantId]/page";
import EntityAdminPage from "@/app/(shell)/w/[tenantId]/[entityId]/admin/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import { MESSAGES } from "@/lib/i18n/messages";
import type {
  AdminOverviewResponse,
  CurrentUserResponse,
  EntityWorkspaceDetailResponse,
  OperatorPartnerDetailResponse,
} from "@/lib/api/client";

const TENANT_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const ENTITY_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";

const mocks = vi.hoisted(() => ({
  fetchCurrentUser: vi.fn(),
  fetchOperatorPartner: vi.fn(),
  fetchOperatorOperators: vi.fn(),
  recordOperatorSubscription: vi.fn(),
  fetchEntityWorkspaceDetail: vi.fn(),
  fetchEntityAdminOverview: vi.fn(),
  createEntityInvitation: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  useParams: () => ({ tenantId: TENANT_ID, entityId: ENTITY_ID }),
  useRouter: () => ({ replace: vi.fn(), refresh: vi.fn(), push: vi.fn() }),
}));

vi.mock("next/link", () => ({
  default: ({ href, children, ...rest }: { href: string; children: React.ReactNode }) => (
    <a href={href} {...rest}>{children}</a>
  ),
}));

const mockUser: CurrentUserResponse = {
  userId: "11111111-1111-1111-1111-111111111101",
  email: "admin@demo.athera.local",
  displayName: "Admin User",
  preferredLocale: "en-US",
  lastSignedInAtUtc: "2026-12-08T00:00:00Z",
  workspaceAccessStatus: "ACTIVE_WORKSPACES",
  authorizedWorkspaceCount: 1,
  mfaEnabled: false,
  isOperator: false,
};

vi.mock("@/components/AppShell", () => ({
  useSessionUser: () => mockUser,
  useRefreshShell: () => vi.fn(),
}));

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return {
    ...actual,
    fetchCurrentUser: (...args: unknown[]) => mocks.fetchCurrentUser(...args),
    fetchOperatorPartner: (...args: unknown[]) => mocks.fetchOperatorPartner(...args),
    fetchOperatorOperators: (...args: unknown[]) => mocks.fetchOperatorOperators(...args),
    recordOperatorSubscription: (...args: unknown[]) => mocks.recordOperatorSubscription(...args),
    fetchEntityWorkspaceDetail: (...args: unknown[]) => mocks.fetchEntityWorkspaceDetail(...args),
    fetchEntityAdminOverview: (...args: unknown[]) => mocks.fetchEntityAdminOverview(...args),
    createEntityInvitation: (...args: unknown[]) => mocks.createEntityInvitation(...args),
  };
});

beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function () {
    this.open = true;
  };
  HTMLDialogElement.prototype.close = function () {
    this.open = false;
  };
});

beforeEach(() => {
  window.localStorage.setItem("athera.locale", "en-US");
  vi.clearAllMocks();
  mocks.fetchCurrentUser.mockResolvedValue({ operatorRole: "SUPER_ADMIN" });
  mocks.fetchOperatorOperators.mockResolvedValue({ operators: [] });
});

function detailFixture(overrides: Partial<OperatorPartnerDetailResponse> = {}): OperatorPartnerDetailResponse {
  return {
    tenantId: TENANT_ID,
    code: "NUSA",
    name: "PT Nusantara",
    status: "ACTIVE",
    entityCount: 1,
    seatsUsed: 2,
    lastSignInAtUtc: null,
    createdAtUtc: "2026-12-01T00:00:00Z",
    entities: [],
    members: [],
    pendingInvitations: [],
    subscriptionHistory: [
      {
        version: 1,
        planName: "Growth",
        status: "ACTIVE",
        billingCycle: "MONTHLY",
        priceAmount: 1500000,
        currencyCode: "IDR",
        seatLimit: 2,
        startsOn: "2026-12-01",
        paidThrough: "2027-01-01",
        notes: null,
        reason: "Initial terms.",
        recordedByDisplayName: "Sales Operator",
        recordedAtUtc: "2026-12-01T00:00:00Z",
      },
    ],
    pendingInvitationSeats: 0,
    seatLimit: 2,
    subscription: {
      version: 1,
      planName: "Growth",
      status: "ACTIVE",
      billingCycle: "MONTHLY",
      priceAmount: 1500000,
      currencyCode: "IDR",
      seatLimit: 2,
      startsOn: "2026-12-01",
      paidThrough: "2027-01-01",
      overdue: false,
    },
    profile: null,
    ...overrides,
  };
}

function renderWithLocale(page: React.ReactElement) {
  return render(<LocaleProvider>{page}</LocaleProvider>);
}

describe("S48 operator subscription section", () => {
  it("shows current terms, seats usage with overage and history", async () => {
    // seatsUsed 3 over limit 2 -> overage badge visible
    mocks.fetchOperatorPartner.mockResolvedValue(detailFixture({ seatsUsed: 3 }));
    renderWithLocale(<OperatorPartnerDetailPage />);
    await waitFor(() => expect(screen.getByText("Record new terms")).toBeInTheDocument());
    expect(screen.getAllByText("Growth").length).toBeGreaterThan(0);
    expect(screen.getByText(/3 \/ 2/)).toBeInTheDocument();
    expect(screen.getByText(/over the limit/)).toBeInTheDocument();
    expect(screen.getByText("History")).toBeInTheDocument();
    expect(screen.getByText("Sales Operator")).toBeInTheDocument();
  });

  it("shows the overdue badge with text, not colour alone", async () => {
    const detail = detailFixture();
    detail.subscription = { ...detail.subscription!, overdue: true };
    mocks.fetchOperatorPartner.mockResolvedValue(detail);
    renderWithLocale(<OperatorPartnerDetailPage />);
    await waitFor(() => expect(screen.getAllByText("Overdue").length).toBeGreaterThan(0));
  });

  it("requires a reason and posts the record-terms payload", async () => {
    mocks.fetchOperatorPartner.mockResolvedValue(detailFixture());
    mocks.recordOperatorSubscription.mockResolvedValue({ termId: "t", version: 2 });
    renderWithLocale(<OperatorPartnerDetailPage />);
    await waitFor(() => expect(screen.getByText("Record new terms")).toBeInTheDocument());
    fireEvent.click(screen.getByText("Record new terms"));
    const submit = await screen.findByText("Record terms");
    fireEvent.click(submit);
    // no reason -> no API call
    expect(mocks.recordOperatorSubscription).not.toHaveBeenCalled();

    fireEvent.change(document.getElementById("sub-reason")!, { target: { value: "Renewal for 2027." } });
    fireEvent.click(document.getElementById("sub-reason")!.closest("form")!.querySelector("button[type=submit]")!);
    await waitFor(() => expect(mocks.recordOperatorSubscription).toHaveBeenCalledTimes(1));
    const [tenantId, payload] = mocks.recordOperatorSubscription.mock.calls[0] as [string, Record<string, unknown>];
    expect(tenantId).toBe(TENANT_ID);
    expect(payload.expectedCurrentVersion).toBe(1);
    expect(payload.planName).toBe("Growth");
    expect(payload.reason).toBe("Renewal for 2027.");
    expect(payload.currencyCode).toBe("IDR");
  });
});

const adminDetail: EntityWorkspaceDetailResponse = {
  tenant: { tenantId: TENANT_ID, code: "NUSA", name: "PT Nusantara", status: "ACTIVE" },
  entity: {
    legalEntityId: ENTITY_ID,
    tenantId: TENANT_ID,
    code: "NUSA-JKT",
    name: "PT Nusantara Distribusi Jakarta",
    functionalCurrencyCode: "IDR",
    countryCode: "ID",
    timeZoneId: "Asia/Jakarta",
    taxRegistrationNpwp: null,
    status: "ACTIVE",
    permissions: ["workspace.view", "admin.manage"],
  },
  effectivePermissions: ["workspace.view", "admin.manage"],
  navigationCapabilities: [],
  serverTimestampUtc: "2026-12-08T00:00:00Z",
};

function overviewFixture(seatLimit: number | null): AdminOverviewResponse {
  return {
    members: [],
    invitations: [],
    policies: [],
    auditEvents: [],
    outboxSummary: { pendingCount: 0, processedCount: 0, failedCount: 0 },
    availablePermissions: [],
    availableRoleTemplates: ["PROCUREMENT_OFFICER"],
    seatLimit,
    seatsUsed: 2,
  } as AdminOverviewResponse;
}

  it("hides partner mutation controls for SUPPORT and shows them for SALES", async () => {
    // SUPPORT: lifecycle, profile and subscription controls are not rendered; recovery path remains visible.
    mocks.fetchCurrentUser.mockResolvedValue({ operatorRole: "SUPPORT" });
    mocks.fetchOperatorPartner.mockResolvedValue(detailFixture());
    const { unmount } = renderWithLocale(<OperatorPartnerDetailPage />);
    await screen.findByRole("heading", { name: /PT Nusantara/ });
    expect(screen.queryByText("Record new terms")).toBeNull();
    expect(screen.queryByRole("button", { name: /suspend/i })).toBeNull();
    unmount();

    // SALES: the mutation controls are rendered.
    mocks.fetchCurrentUser.mockResolvedValue({ operatorRole: "SALES" });
    mocks.fetchOperatorPartner.mockResolvedValue(detailFixture());
    renderWithLocale(<OperatorPartnerDetailPage />);
    await waitFor(() => expect(screen.getByText("Record new terms")).toBeInTheDocument());
  });

describe("S48 customer admin seat display", () => {
  it("shows Seats X / Y when limited", async () => {
    mocks.fetchEntityWorkspaceDetail.mockResolvedValue(adminDetail);
    mocks.fetchEntityAdminOverview.mockResolvedValue(overviewFixture(5));
    renderWithLocale(<EntityAdminPage />);
    await waitFor(() => expect(screen.getByText("2 / 5")).toBeInTheDocument());
    expect(screen.getByText("Seats:")).toBeInTheDocument();
  });

  it("hides the seat counter when unlimited", async () => {
    mocks.fetchEntityWorkspaceDetail.mockResolvedValue(adminDetail);
    mocks.fetchEntityAdminOverview.mockResolvedValue(overviewFixture(null));
    renderWithLocale(<EntityAdminPage />);
    await waitFor(() => expect(mocks.fetchEntityAdminOverview).toHaveBeenCalled());
    expect(screen.queryByText("Seats:")).not.toBeInTheDocument();
  });
});

describe("S48 seat_limit_reached copy", () => {
  it("has plain-language EN and ID messages", () => {
    expect(MESSAGES["en-US"].admin.errors.seat_limit_reached).toMatch(/seats/i);
    expect(MESSAGES["id-ID"].admin.errors.seat_limit_reached).toMatch(/kursi/i);
  });
});
