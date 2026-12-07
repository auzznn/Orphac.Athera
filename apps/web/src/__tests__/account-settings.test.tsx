import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { beforeAll, expect, it, vi } from "vitest";
import LoginPage from "@/app/login/page";
import ProfilePage from "@/app/(shell)/profile/page";
import { AccountSettingsTabs } from "@/components/profile/AccountSettingsTabs";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import { ThemeProvider } from "@/lib/theme/ThemeProvider";
import {
  completeMfaLogin,
  fetchAuthSessions,
  fetchSecurityEvents,
  loginWithPassword,
  revokeAuthSession,
} from "@/lib/api/client";

const mockUser = {
  userId: "9b8f1c1a-0000-4000-8000-000000000001",
  email: "rina.utami@demo.athera.local",
  displayName: "Rina Utami",
  preferredLocale: "id-ID",
  lastSignedInAtUtc: "2026-11-18T00:00:00Z",
  workspaceAccessStatus: "authorized",
  authorizedWorkspaceCount: 1,
  mfaEnabled: true,
  isOperator: false,
};

const { replace } = vi.hoisted(() => ({ replace: vi.fn() }));

vi.mock("next/navigation", () => ({ useRouter: () => ({ replace, refresh: vi.fn() }) }));

vi.mock("@/components/AppShell", () => ({
  useSessionUser: () => mockUser,
  useRefreshShell: () => vi.fn().mockResolvedValue(undefined),
}));

vi.mock("@/lib/api/client", () => ({
  ensureCsrfToken: vi.fn().mockResolvedValue("test"),
  loginWithPassword: vi.fn(),
  completeMfaLogin: vi.fn(),
  changePassword: vi.fn(),
  requestEmailChange: vi.fn(),
  confirmEmailChange: vi.fn(),
  revokeEmailChange: vi.fn(),
  resetMfa: vi.fn(),
  confirmMfaReset: vi.fn(),
  disableMfa: vi.fn(),
  generateRecoveryCodes: vi.fn(),
  setupMfa: vi.fn(),
  verifyMfa: vi.fn(),
  fetchPasskeys: vi.fn().mockResolvedValue({ configured: true, passkeys: [] }),
  fetchPasskeyRegistrationOptions: vi.fn(),
  registerPasskey: vi.fn(),
  deletePasskey: vi.fn(),
  fetchPasskeyStepUpOptions: vi.fn(),
  fetchAuthSessions: vi.fn(),
  revokeAuthSession: vi.fn(),
  revokeOtherSessions: vi.fn(),
  fetchSecurityEvents: vi.fn(),
  setCsrfToken: vi.fn(),
  STEP_UP_REQUIRED_EVENT: "athera:step-up-required",
}));

// jsdom lacks HTMLDialogElement modal support
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function () {
    this.open = true;
  };
  HTMLDialogElement.prototype.close = function () {
    this.open = false;
  };
});

const sessions = {
  sessions: [
    {
      sessionId: "9b8f1c1a-0000-4000-8000-000000000010",
      createdAtUtc: "2026-11-18T01:00:00Z",
      lastSeenAtUtc: "2026-11-18T02:00:00Z",
      absoluteExpiryUtc: "2026-11-19T01:00:00Z",
      ipAddress: "10.1.2.3",
      userAgent: "TestBrowser/1.0 (desktop)",
      isCurrent: true,
    },
    {
      sessionId: "9b8f1c1a-0000-4000-8000-000000000020",
      createdAtUtc: "2026-11-17T01:00:00Z",
      lastSeenAtUtc: "2026-11-17T02:00:00Z",
      absoluteExpiryUtc: "2026-11-18T01:00:00Z",
      ipAddress: "10.4.5.6",
      userAgent: "TestBrowser/1.0 (mobile)",
      isCurrent: false,
    },
  ],
};

const events = {
  events: [
    { eventType: "SESSION_CREATED", occurredAtUtc: "2026-11-18T02:00:00Z", ipAddress: "10.1.2.3" },
    { eventType: "STEP_UP_SUCCEEDED", occurredAtUtc: "2026-11-18T02:05:00Z", ipAddress: null },
  ],
};

it("switches tabs with click and arrow keys and revokes a non-current session", async () => {
  vi.mocked(fetchAuthSessions).mockResolvedValue(sessions);
  vi.mocked(fetchSecurityEvents).mockResolvedValue(events);
  vi.mocked(revokeAuthSession).mockResolvedValue(true);

  render(
    <LocaleProvider>
      <AccountSettingsTabs>
        <p>Profile content</p>
      </AccountSettingsTabs>
    </LocaleProvider>,
  );

  const tablist = screen.getByRole("tablist");
  const tabs = within(tablist).getAllByRole("tab");
  expect(tabs).toHaveLength(4);
  expect(tabs[0]).toHaveAttribute("aria-selected", "true");
  expect(screen.getByText("Profile content")).toBeInTheDocument();

  const sessionsTab = tabs[2];
  fireEvent.keyDown(sessionsTab, { key: "ArrowRight" });
  const activityTab = screen.getByRole("tab", {
    name: /Aktivitas keamanan|Security Activity/,
  });
  expect(activityTab).toHaveAttribute("aria-selected", "true");

  fireEvent.keyDown(activityTab, { key: "ArrowLeft" });
  const sessionsTabActive = screen.getByRole("tab", {
    name: /Sesi & perangkat|Sessions & Devices/,
  });
  expect(sessionsTabActive).toHaveAttribute("aria-selected", "true");

  const currentBadge = await screen.findByText(/Perangkat ini|This device/);
  expect(currentBadge).toBeInTheDocument();
  expect(screen.getByText(/10\.4\.5\.6/)).toBeInTheDocument();

  const revokeButtons = screen.getAllByRole("button", {
    name: (name) => name === "Akhiri sesi" || name === "End session",
  });
  fireEvent.click(revokeButtons[1]);

  const dialog = await screen.findByRole("dialog");
  const confirm = within(dialog).getByRole("button", { name: /Akhiri sesi|End session/ });
  fireEvent.click(confirm);

  await waitFor(() =>
    expect(revokeAuthSession).toHaveBeenCalledWith("9b8f1c1a-0000-4000-8000-000000000020"),
  );
  await waitFor(() => expect(screen.queryByText(/10\.4\.5\.6/)).not.toBeInTheDocument());
  expect(replace).not.toHaveBeenCalled();
});

it("renders friendly labels for security events on the activity tab", async () => {
  vi.mocked(fetchSecurityEvents).mockResolvedValue(events);
  vi.mocked(fetchAuthSessions).mockResolvedValue(sessions);

  render(
    <LocaleProvider>
      <AccountSettingsTabs>
        <p>Profile content</p>
      </AccountSettingsTabs>
    </LocaleProvider>,
  );

  fireEvent.click(
    screen.getByRole("tab", { name: /Aktivitas keamanan|Security Activity/ }),
  );
  expect(await screen.findByText(/Sesi masuk dibuat|Sign-in session created/)).toBeInTheDocument();
  expect(
    screen.getByText(/Verifikasi ulang berhasil|Step-up verification succeeded/),
  ).toBeInTheDocument();
});

it("confirms theme changes from the account profile", async () => {
  window.localStorage.setItem("athera.locale", "en-US");
  window.localStorage.removeItem("athera.theme");

  render(
    <LocaleProvider>
      <ThemeProvider>
        <ProfilePage />
      </ThemeProvider>
    </LocaleProvider>,
  );

  const appearance = screen.getByRole("group", { name: "Appearance" });
  fireEvent.click(within(appearance).getByRole("button", { name: "Dark" }));
  const dialog = await screen.findByRole("dialog");
  expect(dialog).toHaveTextContent("Switch to Dark?");
  fireEvent.click(within(dialog).getByRole("button", { name: "Change appearance" }));

  await waitFor(() => {
    expect(window.localStorage.getItem("athera.theme")).toBe("dark");
    expect(document.documentElement).toHaveAttribute("data-theme", "dark");
  });
});

it("confirms dark theme changes with Indonesian profile labels", async () => {
  window.localStorage.setItem("athera.locale", "id-ID");
  window.localStorage.removeItem("athera.theme");

  render(
    <LocaleProvider>
      <ThemeProvider>
        <ProfilePage />
      </ThemeProvider>
    </LocaleProvider>,
  );

  const appearance = screen.getByRole("group", { name: "Tampilan" });
  fireEvent.click(within(appearance).getByRole("button", { name: "Gelap" }));
  const dialog = await screen.findByRole("dialog");
  expect(dialog).toHaveTextContent("Ganti tampilan ke Gelap?");
  fireEvent.click(within(dialog).getByRole("button", { name: "Ganti tampilan" }));

  await waitFor(() => {
    expect(window.localStorage.getItem("athera.theme")).toBe("dark");
    expect(document.documentElement).toHaveAttribute("data-theme", "dark");
  });
});

it("sends recoveryCode instead of code when the login recovery method is selected", async () => {
  vi.mocked(loginWithPassword).mockRejectedValue({ errorCode: "mfa_challenge_required" });
  vi.mocked(completeMfaLogin).mockResolvedValue({} as Awaited<ReturnType<typeof completeMfaLogin>>);

  const { container } = render(
    <LocaleProvider>
      <LoginPage />
    </LocaleProvider>,
  );
  fireEvent.change(container.querySelector("#email")!, { target: { value: "test@example.invalid" } });
  fireEvent.change(container.querySelector("#password")!, { target: { value: "test-password" } });
  fireEvent.submit(container.querySelector("form")!);

  const recoveryTab = await screen.findByRole("tab", { name: /Kode pemulihan|Recovery code/ });
  fireEvent.click(recoveryTab);

  const codeInput = container.querySelector("#mfaCode")!;
  fireEvent.change(codeInput, { target: { value: "ABCDE-12345" } });
  fireEvent.submit(container.querySelector("form")!);

  await waitFor(() => expect(completeMfaLogin).toHaveBeenCalledWith("ABCDE-12345", "recovery"));
});
