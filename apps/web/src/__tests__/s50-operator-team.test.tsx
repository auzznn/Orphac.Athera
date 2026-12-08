import React from "react";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi, beforeAll, beforeEach } from "vitest";
import OperatorTeamPage from "@/app/(operator)/operator/team/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import type { CurrentUserResponse, OperatorRosterResponse } from "@/lib/api/client";

const mocks = vi.hoisted(() => ({
  fetchOperatorOperators: vi.fn(),
  fetchCurrentUser: vi.fn(),
  createOperator: vi.fn(),
  changeOperatorRole: vi.fn(),
  setOperatorState: vi.fn(),
  issueOperatorSetupLink: vi.fn(),
  requestSuperAdmin: vi.fn(),
  decideSuperAdminRequest: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn(), refresh: vi.fn(), push: vi.fn() }),
  usePathname: () => "/operator/team",
  useParams: () => ({}),
}));

vi.mock("next/link", () => ({
  default: ({ href, children, ...rest }: { href: string; children: React.ReactNode }) => (
    <a href={href} {...rest}>{children}</a>
  ),
}));

vi.mock("@/lib/api/client", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/api/client")>();
  return {
    ...actual,
    fetchOperatorOperators: mocks.fetchOperatorOperators,
    fetchCurrentUser: mocks.fetchCurrentUser,
    createOperator: mocks.createOperator,
    changeOperatorRole: mocks.changeOperatorRole,
    setOperatorState: mocks.setOperatorState,
    issueOperatorSetupLink: mocks.issueOperatorSetupLink,
    requestSuperAdmin: mocks.requestSuperAdmin,
    decideSuperAdminRequest: mocks.decideSuperAdminRequest,
  };
});

const superAdminUser: CurrentUserResponse = {
  userId: "11111111-1111-1111-1111-111111111101",
  email: "boss@orphac.internal",
  displayName: "Boss",
  preferredLocale: "en-US",
  lastSignedInAtUtc: null,
  workspaceAccessStatus: "NO_WORKSPACES",
  authorizedWorkspaceCount: 0,
  mfaEnabled: true,
  isOperator: true,
  operatorRole: "SUPER_ADMIN",
} as CurrentUserResponse;

const roster: OperatorRosterResponse = {
  operators: [
    {
      userId: superAdminUser.userId,
      displayName: "Boss",
      email: "boss@orphac.internal",
      role: "SUPER_ADMIN",
      status: "ACTIVE",
      mfaEnrolled: true,
      lastSignedInAtUtc: "2026-12-08T01:00:00Z",
      createdAtUtc: "2026-12-01T00:00:00Z",
      createdBy: "cli",
      version: 1,
    },
    {
      userId: "22222222-2222-2222-2222-222222222202",
      displayName: "Seller",
      email: "seller@orphac.internal",
      role: "SALES",
      status: "ACTIVE",
      mfaEnrolled: false,
      lastSignedInAtUtc: null,
      createdAtUtc: "2026-12-02T00:00:00Z",
      createdBy: "console",
      version: 3,
    },
  ],
  pendingRequests: [
    {
      requestId: "33333333-3333-3333-3333-333333333303",
      targetUserId: "22222222-2222-2222-2222-222222222202",
      targetDisplayName: "Seller",
      requestedByUserId: "44444444-4444-4444-4444-444444444404",
      requestedByDisplayName: "Other Admin",
      reason: "Coverage",
      createdAtUtc: "2026-12-07T00:00:00Z",
      expiresAtUtc: "2026-12-14T00:00:00Z",
    },
  ],
} as OperatorRosterResponse;

function renderPage() {
  return render(<LocaleProvider><OperatorTeamPage /></LocaleProvider>);
}

beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function () {
    this.open = true;
  };
  HTMLDialogElement.prototype.close = function () {
    this.open = false;
  };
});

describe("S50 operator team page", () => {
  beforeEach(() => {
    window.localStorage.setItem("athera.locale", "en-US");
    vi.clearAllMocks();
    mocks.fetchOperatorOperators.mockResolvedValue(roster);
    mocks.fetchCurrentUser.mockResolvedValue(superAdminUser);
  });

  it("renders the roster with roles, statuses and pending requests", async () => {
    renderPage();
    expect((await screen.findAllByText("Seller")).length).toBeGreaterThan(0);
    expect(screen.getAllByText("seller@orphac.internal").length).toBeGreaterThan(0);
    expect(screen.getByText("Coverage")).toBeInTheDocument();
    // super admin sees actions for others but not for themselves
    expect(screen.getAllByText("You cannot change your own account here.").length).toBeGreaterThan(0);
    expect(screen.getAllByRole("button", { name: "Disable" }).length).toBeGreaterThan(0);
  });

  it("hides actions for non-super-admin viewers", async () => {
    mocks.fetchCurrentUser.mockResolvedValue({ ...superAdminUser, operatorRole: "SALES" } as CurrentUserResponse);
    renderPage();
    expect((await screen.findAllByText("Seller")).length).toBeGreaterThan(0);
    expect(screen.queryByRole("button", { name: "Add operator" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Disable" })).not.toBeInTheDocument();
  });

  it("creates an operator with reason and shows the masked receipt once", async () => {
    mocks.createOperator.mockResolvedValue({
      userId: "x",
      setupLink: "http://localhost:3200/setup-account#token=secret-token-value",
      expiresAtUtc: "2026-12-11T00:00:00Z",
    });
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: "Add operator" }));
    fireEvent.change(screen.getByLabelText("Email"), { target: { value: "new@orphac.internal" } });
    fireEvent.change(screen.getByLabelText("Display name"), { target: { value: "New Op" } });
    fireEvent.change(screen.getByLabelText(/Reason/), { target: { value: "Growing the team" } });
    fireEvent.click(screen.getByRole("button", { name: "Create operator" }));
    await waitFor(() => expect(mocks.createOperator).toHaveBeenCalledWith("new@orphac.internal", "New Op", "SALES", "Growing the team"));
    const receipt = await screen.findByTestId("setup-link-receipt");
    expect(receipt.textContent).toContain("••••");
    expect(receipt.textContent).not.toContain("secret-token-value");
  });

  it("requires a reason before submitting a disable", async () => {
    renderPage();
    fireEvent.click((await screen.findAllByRole("button", { name: "Disable" }))[0]);
    fireEvent.change(screen.getByLabelText(/Reason/), { target: { value: "   " } });
    fireEvent.click(screen.getByRole("button", { name: "Yes" }));
    expect(await screen.findByRole("alert")).toBeInTheDocument();
    expect(mocks.setOperatorState).not.toHaveBeenCalled();
  });

  it("disables an operator with version and reason", async () => {
    mocks.setOperatorState.mockResolvedValue({ userId: "x", changed: true });
    renderPage();
    fireEvent.click((await screen.findAllByRole("button", { name: "Disable" }))[0]);
    fireEvent.change(screen.getByLabelText(/Reason/), { target: { value: "Offboarding" } });
    fireEvent.click(screen.getByRole("button", { name: "Yes" }));
    await waitFor(() => expect(mocks.setOperatorState).toHaveBeenCalledWith("22222222-2222-2222-2222-222222222202", "disable", 3, "Offboarding"));
  });

  it("shows approve and reject for a second super admin on a pending request", async () => {
    renderPage();
    expect(await screen.findByRole("button", { name: "Approve" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Reject" })).toBeInTheDocument();
  });

  it("hides approve for the requester but shows cancel", async () => {
    mocks.fetchCurrentUser.mockResolvedValue({ ...superAdminUser, userId: "44444444-4444-4444-4444-444444444404" } as CurrentUserResponse);
    renderPage();
    await screen.findAllByText("Seller");
    expect(screen.queryByRole("button", { name: "Approve" })).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Cancel" })).toBeInTheDocument();
  });

  it("renders Indonesian copy", async () => {
    window.localStorage.setItem("athera.locale", "id-ID");
    renderPage();
    expect(await screen.findByText("Tim")).toBeInTheDocument();
    expect(screen.getByText("Tambah operator")).toBeInTheDocument();
    window.localStorage.setItem("athera.locale", "en-US");
  });
});
