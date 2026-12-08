import React from "react";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi, beforeEach, beforeAll } from "vitest";
import OperatorUserDetailPage from "@/app/(operator)/operator/users/[userId]/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import type { OperatorUserDetailResponse } from "@/lib/api/client";

const USER_ID = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01";

const mocks = vi.hoisted(() => ({
  fetchCurrentUser: vi.fn(),
  fetchOperatorUser: vi.fn(),
  operatorUserAction: vi.fn(),
  revokeOperatorUserSessions: vi.fn(),
  issueOperatorUserSetupLink: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  useParams: () => ({ userId: USER_ID }),
  useRouter: () => ({ replace: vi.fn(), refresh: vi.fn(), push: vi.fn() }),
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
    fetchCurrentUser: (...args: unknown[]) => mocks.fetchCurrentUser(...args),
    fetchOperatorUser: (...args: unknown[]) => mocks.fetchOperatorUser(...args),
    operatorUserAction: (...args: unknown[]) => mocks.operatorUserAction(...args),
    revokeOperatorUserSessions: (...args: unknown[]) => mocks.revokeOperatorUserSessions(...args),
    issueOperatorUserSetupLink: (...args: unknown[]) => mocks.issueOperatorUserSetupLink(...args),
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
});

function detail(overrides: Partial<OperatorUserDetailResponse> = {}): OperatorUserDetailResponse {
  return {
    userId: USER_ID,
    email: "person@customer.example",
    displayName: "Customer Person",
    isActive: true,
    mfaEnabled: false,
    lastSignInAtUtc: null,
    workspaceCount: 1,
    isOperator: false,
    lockedOut: false,
    memberships: [],
    liveSessions: [],
    ...overrides,
  };
}

function renderPage() {
  return render(
    <LocaleProvider>
      <OperatorUserDetailPage />
    </LocaleProvider>,
  );
}

describe("S49 operator user actions", () => {
  it("renders the actions area with deactivate, sign-out and reset actions for an active customer account", async () => {
    mocks.fetchOperatorUser.mockResolvedValue(detail());
    renderPage();
    expect(await screen.findByRole("heading", { name: "Account actions" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Deactivate account" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Sign out everywhere" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Send reset link" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Reactivate account" })).toBeNull();
  });

  it("shows reactivate instead of deactivate for an inactive account", async () => {
    mocks.fetchOperatorUser.mockResolvedValue(detail({ isActive: false }));
    renderPage();
    expect(await screen.findByRole("button", { name: "Reactivate account" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Deactivate account" })).toBeNull();
  });

  it("disables all actions with an explanation on operator accounts", async () => {
    mocks.fetchOperatorUser.mockResolvedValue(detail({ isOperator: true }));
    renderPage();
    expect(await screen.findByText(/managed only through the deployment command line/)).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Deactivate account" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Sign out everywhere" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Send reset link" })).toBeNull();
  });

  it("deactivate flow posts reason and shows plain consequence copy", async () => {
    mocks.fetchOperatorUser.mockResolvedValue(detail());
    mocks.operatorUserAction.mockResolvedValue({ userId: USER_ID, changed: true });
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: "Deactivate account" }));
    expect(screen.getByText(/signed out of every session immediately/)).toBeTruthy();

    // confirm without a reason is blocked locally
    const confirmButtons = screen.getAllByRole("button", { name: "Deactivate account" });
    fireEvent.click(confirmButtons[confirmButtons.length - 1]);
    expect(mocks.operatorUserAction).not.toHaveBeenCalled();
    expect(await screen.findByRole("alert")).toBeTruthy();

    fireEvent.change(screen.getByLabelText("Reason"), { target: { value: "Fraud investigation" } });
    fireEvent.click(screen.getAllByRole("button", { name: "Deactivate account" }).at(-1)!);
    await waitFor(() => expect(mocks.operatorUserAction).toHaveBeenCalledWith(USER_ID, "deactivate", "Fraud investigation"));
    expect(await screen.findByText("Account deactivated.")).toBeTruthy();
  });

  it("reset link flow shows the masked once-only receipt and never renders the raw token", async () => {
    mocks.fetchOperatorUser.mockResolvedValue(detail());
    const link = "http://127.0.0.1:3210/setup-account#token=supersecrettokenvalue";
    mocks.issueOperatorUserSetupLink.mockResolvedValue({ userId: USER_ID, setupLink: link });
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: "Send reset link" }));
    expect(screen.getByText(/not cleared/)).toBeTruthy();
    fireEvent.change(screen.getByLabelText("Reason"), { target: { value: "User forgot password" } });
    fireEvent.click(screen.getByRole("button", { name: "Issue reset link" }));
    await waitFor(() => expect(mocks.issueOperatorUserSetupLink).toHaveBeenCalledWith(USER_ID, "User forgot password"));
    expect(await screen.findByText("Reset link issued")).toBeTruthy();
    expect(document.body.textContent).not.toContain("supersecrettokenvalue");
    expect(document.body.textContent).toContain("••••••••••");
  });

  it("revoke sessions reports the count in the notice", async () => {
    mocks.fetchOperatorUser.mockResolvedValue(detail());
    mocks.revokeOperatorUserSessions.mockResolvedValue({ userId: USER_ID, revokedCount: 3 });
    renderPage();
    fireEvent.click(await screen.findByRole("button", { name: "Sign out everywhere" }));
    fireEvent.change(screen.getByLabelText("Reason"), { target: { value: "Suspicious device" } });
    fireEvent.click(screen.getAllByRole("button", { name: "Sign out everywhere" }).at(-1)!);
    await waitFor(() => expect(mocks.revokeOperatorUserSessions).toHaveBeenCalledWith(USER_ID, "Suspicious device"));
    expect((await screen.findByRole("status")).textContent).toContain("3");
  });

  it("hides the action buttons for SALES and shows them for SUPPORT", async () => {
    mocks.fetchCurrentUser.mockResolvedValue({ operatorRole: "SALES" });
    mocks.fetchOperatorUser.mockResolvedValue(detail());
    const { unmount } = renderPage();
    expect(await screen.findByRole("heading", { name: "Account actions" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Deactivate account" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Sign out everywhere" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Send reset link" })).toBeNull();
    unmount();

    mocks.fetchCurrentUser.mockResolvedValue({ operatorRole: "SUPPORT" });
    mocks.fetchOperatorUser.mockResolvedValue(detail());
    renderPage();
    expect(await screen.findByRole("button", { name: "Deactivate account" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Sign out everywhere" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Send reset link" })).toBeTruthy();
  });

  it("renders Indonesian copy in id-ID", async () => {
    window.localStorage.setItem("athera.locale", "id-ID");
    mocks.fetchOperatorUser.mockResolvedValue(detail());
    renderPage();
    expect(await screen.findByRole("heading", { name: "Tindakan akun" })).toBeTruthy();
    expect(await screen.findByRole("button", { name: "Nonaktifkan akun" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Keluarkan dari semua sesi" })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Kirim tautan pengaturan ulang" }));
    expect(screen.getByText(/tidak dihapus/)).toBeTruthy();
  });
});
