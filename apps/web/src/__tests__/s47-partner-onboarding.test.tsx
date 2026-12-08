import React from "react";
import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it, vi, beforeEach, beforeAll } from "vitest";
import OperatorNewPartnerPage from "@/app/(operator)/operator/partners/new/page";
import OperatorPartnerDetailPage from "@/app/(operator)/operator/partners/[tenantId]/page";
import SetupAccountPage from "@/app/setup-account/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import type { OperatorPartnerDetailResponse } from "@/lib/api/client";

const mocks = vi.hoisted(() => ({
  params: { tenantId: "tenant-1" } as Record<string, string>,
  createOperatorPartner: vi.fn(),
  fetchOperatorOperators: vi.fn(),
  fetchCurrentUser: vi.fn(),
  fetchOperatorPartner: vi.fn(),
  transitionOperatorPartner: vi.fn(),
  updateOperatorPartnerProfile: vi.fn(),
  addOperatorEntityAdmin: vi.fn(),
  submitAccountSetup: vi.fn(),
  ensureCsrfToken: vi.fn(),
  replace: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  useParams: () => mocks.params,
  useRouter: () => ({ replace: mocks.replace, refresh: vi.fn(), push: vi.fn() }),
}));

vi.mock("next/link", () => ({
  default: ({ href, children, ...rest }: { href: string; children: React.ReactNode }) => (
    <a href={href} {...rest}>{children}</a>
  ),
}));

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return {
    ...actual,
    createOperatorPartner: (...args: unknown[]) => mocks.createOperatorPartner(...args),
    fetchOperatorOperators: (...args: unknown[]) => mocks.fetchOperatorOperators(...args),
    fetchCurrentUser: (...args: unknown[]) => mocks.fetchCurrentUser(...args),
    fetchOperatorPartner: (...args: unknown[]) => mocks.fetchOperatorPartner(...args),
    transitionOperatorPartner: (...args: unknown[]) => mocks.transitionOperatorPartner(...args),
    updateOperatorPartnerProfile: (...args: unknown[]) => mocks.updateOperatorPartnerProfile(...args),
    addOperatorEntityAdmin: (...args: unknown[]) => mocks.addOperatorEntityAdmin(...args),
    submitAccountSetup: (...args: unknown[]) => mocks.submitAccountSetup(...args),
    ensureCsrfToken: (...args: unknown[]) => mocks.ensureCsrfToken(...args),
  };
});

function renderPage(page: React.ReactElement) {
  return render(<LocaleProvider>{page}</LocaleProvider>);
}

const detail: OperatorPartnerDetailResponse = {
  tenantId: "tenant-1",
  code: "NUSA",
  name: "PT Nusantara Niaga Utama",
  status: "ACTIVE",
  entityCount: 1,
  subscription: null,
  seatsUsed: 1,
  lastSignInAtUtc: null,
  createdAtUtc: "2026-12-07T00:00:00Z",
  entities: [
    {
      entityId: "entity-1",
      code: "NUSA-JKT",
      name: "PT Nusantara Distribusi Jakarta",
      status: "ACTIVE",
      operationalStatus: "CUTOVER",
      createdAtUtc: "2026-12-07T00:00:00Z",
      hasActiveAdmin: false,
    },
  ],
  members: [],
  pendingInvitations: [],
    subscriptionHistory: [],
    pendingInvitationSeats: 0,
    seatLimit: null,
  profile: {
    legalName: "PT Nusantara Distribusi",
    contactName: "Ayu Lestari",
    contactEmail: "ayu@example.test",
    contactPhone: null,
    accountOwnerUserId: null,
    accountOwnerDisplayName: null,
    notes: null,
    version: 1,
  },
};

// jsdom lacks HTMLDialogElement modal support
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function () {
    this.open = true;
  };
  HTMLDialogElement.prototype.close = function () {
    this.open = false;
  };
});

beforeEach(() => {
  vi.clearAllMocks();
  mocks.fetchCurrentUser.mockResolvedValue({ operatorRole: "SUPER_ADMIN" });
  window.localStorage.clear();
  mocks.fetchOperatorOperators.mockResolvedValue({ operators: [{ userId: "op-1", displayName: "Sales One", email: "sales@orphac.test" }] });
  mocks.fetchOperatorPartner.mockResolvedValue(detail);
  mocks.ensureCsrfToken.mockResolvedValue("csrf");
});

describe("operator new partner page", () => {
  it("submits the onboarding form and shows the one-time receipt", async () => {
    mocks.createOperatorPartner.mockResolvedValue({
      tenantId: "tenant-1",
      entityId: "entity-1",
      adminUserId: "user-1",
      setupLink: "http://localhost/setup-account#token=secret",
    });
    renderPage(<OperatorNewPartnerPage />);
    fireEvent.change(screen.getByLabelText("Workspace code"), { target: { value: "NUSA" } });
    fireEvent.change(screen.getByLabelText("Workspace name"), { target: { value: "PT Nusantara" } });
    fireEvent.change(screen.getByLabelText("Entity code"), { target: { value: "NUSA-JKT" } });
    fireEvent.change(screen.getByLabelText("Entity name"), { target: { value: "PT Nusantara Jakarta" } });
    fireEvent.change(screen.getByLabelText("Legal name"), { target: { value: "PT Nusantara" } });
    fireEvent.change(screen.getByLabelText("Contact person"), { target: { value: "Ayu" } });
    fireEvent.change(screen.getByLabelText("Contact email"), { target: { value: "ayu@example.test" } });
    fireEvent.change(screen.getByLabelText("Admin email"), { target: { value: "admin@example.test" } });
    fireEvent.change(screen.getByLabelText("Admin display name"), { target: { value: "Admin" } });
    fireEvent.change(screen.getByLabelText("Reason", { selector: "textarea" }), { target: { value: "New sales contract" } });
    fireEvent.click(screen.getByRole("button", { name: "Create partner workspace" }));
    await waitFor(() => expect(mocks.createOperatorPartner).toHaveBeenCalled());
    const payload = mocks.createOperatorPartner.mock.calls[0][0] as { tenantCode: string; reason: string };
    expect(payload.tenantCode).toBe("NUSA");
    expect(payload.reason).toBe("New sales contract");
    await screen.findByTestId("receipt-panel");
    expect(screen.getByTestId("setup-link").textContent).toContain("setup-account#token=");
  });

  it("surfaces API error codes", async () => {
    const err = new Error("conflict") as Error & { errorCode?: string };
    err.errorCode = "partner_code_taken";
    mocks.createOperatorPartner.mockRejectedValue(err);
    renderPage(<OperatorNewPartnerPage />);
    fireEvent.change(screen.getByLabelText("Workspace code"), { target: { value: "NUSA" } });
    fireEvent.change(screen.getByLabelText("Workspace name"), { target: { value: "PT Nusantara" } });
    fireEvent.change(screen.getByLabelText("Entity code"), { target: { value: "NUSA-JKT" } });
    fireEvent.change(screen.getByLabelText("Entity name"), { target: { value: "PT Nusantara Jakarta" } });
    fireEvent.change(screen.getByLabelText("Legal name"), { target: { value: "PT Nusantara" } });
    fireEvent.change(screen.getByLabelText("Contact person"), { target: { value: "Ayu" } });
    fireEvent.change(screen.getByLabelText("Contact email"), { target: { value: "ayu@example.test" } });
    fireEvent.change(screen.getByLabelText("Admin email"), { target: { value: "admin@example.test" } });
    fireEvent.change(screen.getByLabelText("Admin display name"), { target: { value: "Admin" } });
    fireEvent.change(screen.getByLabelText("Reason", { selector: "textarea" }), { target: { value: "New sales contract" } });
    fireEvent.click(screen.getByRole("button", { name: "Create partner workspace" }));
    await waitFor(() => expect(screen.getByRole("alert").textContent).toContain("already in use"));
  });
});

describe("operator partner detail lifecycle", () => {
  it("shows profile, suspend action and add-admin for adminless entities", async () => {
    renderPage(<OperatorPartnerDetailPage />);
    await screen.findByText("Commercial profile");
    expect(screen.getByText("PT Nusantara Distribusi")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Suspend" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Add admin" })).toBeTruthy();
  });

  it("suspend requires a reason and calls the transition endpoint", async () => {
    mocks.transitionOperatorPartner.mockResolvedValue({ tenantId: "tenant-1", status: "SUSPENDED", changed: true });
    renderPage(<OperatorPartnerDetailPage />);
    await screen.findByText("Commercial profile");
    fireEvent.click(screen.getByRole("button", { name: "Suspend" }));
    const dialog = screen.getByRole("dialog");
    fireEvent.change(within(dialog).getByLabelText("Reason", { selector: "textarea" }), { target: { value: "Payment overdue" } });
    fireEvent.click(within(dialog).getByRole("button", { name: "Suspend workspace" }));
    await waitFor(() => expect(mocks.transitionOperatorPartner).toHaveBeenCalledWith("tenant-1", "suspend", "Payment overdue"));
  });

  it("hides add-admin when entity already has an admin", async () => {
    mocks.fetchOperatorPartner.mockResolvedValue({
      ...detail,
      entities: [{ ...detail.entities[0], hasActiveAdmin: true }],
    });
    renderPage(<OperatorPartnerDetailPage />);
    await screen.findByText("Commercial profile");
    expect(screen.queryByRole("button", { name: "Add admin" })).toBeNull();
  });
});

describe("setup-account page", () => {
  it("shows invalid-link state without a token", async () => {
    window.history.replaceState(null, "", "/setup-account");
    renderPage(<SetupAccountPage />);
    await screen.findByText("Link not valid");
  });

  it("submits the token and password from the hash", async () => {
    window.history.replaceState(null, "", "/setup-account#token=tok-123");
    mocks.submitAccountSetup.mockResolvedValue(undefined);
    renderPage(<SetupAccountPage />);
    const passwordInputs = await screen.findAllByLabelText(/password/i);
    fireEvent.change(passwordInputs[0], { target: { value: "Str0ng!Pass" } });
    fireEvent.change(screen.getByLabelText("Repeat password"), { target: { value: "Str0ng!Pass" } });
    fireEvent.click(screen.getByRole("button", { name: "Set password" }));
    await waitFor(() => expect(mocks.submitAccountSetup).toHaveBeenCalledWith("tok-123", "Str0ng!Pass"));
    await screen.findByText("Your account is ready");
    expect(window.location.hash).toBe("");
  });

  it("blocks mismatched passwords locally", async () => {
    window.history.replaceState(null, "", "/setup-account#token=tok-123");
    renderPage(<SetupAccountPage />);
    const passwordInputs = await screen.findAllByLabelText(/password/i);
    fireEvent.change(passwordInputs[0], { target: { value: "Str0ng!Pass" } });
    fireEvent.change(screen.getByLabelText("Repeat password"), { target: { value: "Other123!" } });
    fireEvent.click(screen.getByRole("button", { name: "Set password" }));
    await screen.findByText("The two passwords do not match.");
    expect(mocks.submitAccountSetup).not.toHaveBeenCalled();
  });
});
