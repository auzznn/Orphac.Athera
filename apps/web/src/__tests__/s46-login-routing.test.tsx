import React from "react";
import { fireEvent, render, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import LoginPage from "@/app/login/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import type { CurrentUserResponse } from "@/lib/api/client";

const mocks = vi.hoisted(() => ({
  replace: vi.fn(),
  loginWithPassword: vi.fn(),
  completeMfaLogin: vi.fn(),
  fetchCurrentUser: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: mocks.replace, refresh: vi.fn() }),
}));

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return {
    ...actual,
    ensureCsrfToken: vi.fn().mockResolvedValue("csrf"),
    loginWithPassword: mocks.loginWithPassword,
    completeMfaLogin: mocks.completeMfaLogin,
    fetchCurrentUser: mocks.fetchCurrentUser,
  };
});

function user(overrides: Partial<CurrentUserResponse>): CurrentUserResponse {
  return {
    userId: "user-1",
    email: "sales.operator@demo.athera.local",
    displayName: "Sales Operator",
    preferredLocale: "id-ID",
    lastSignedInAtUtc: null,
    workspaceAccessStatus: "NO_WORKSPACES",
    authorizedWorkspaceCount: 0,
    mfaEnabled: true,
    isOperator: true,
    ...overrides,
  };
}

describe("S46 post-login operator routing", () => {
  it("lands a zero-workspace operator on /operator", async () => {
    mocks.loginWithPassword.mockResolvedValue({});
    mocks.fetchCurrentUser.mockResolvedValue(user({}));
    const { container } = render(<LocaleProvider><LoginPage /></LocaleProvider>);

    fireEvent.change(container.querySelector("#email")!, { target: { value: "sales.operator@demo.athera.local" } });
    fireEvent.change(container.querySelector("#password")!, { target: { value: "password" } });
    fireEvent.submit(container.querySelector("form")!);

    await waitFor(() => expect(mocks.replace).toHaveBeenCalledWith("/operator"));
  });

  it("keeps workspace users on the normal post-login route", async () => {
    mocks.replace.mockClear();
    mocks.loginWithPassword.mockResolvedValue({});
    mocks.fetchCurrentUser.mockResolvedValue(user({ isOperator: false, authorizedWorkspaceCount: 1, workspaceAccessStatus: "ACTIVE_WORKSPACES" }));
    const { container } = render(<LocaleProvider><LoginPage /></LocaleProvider>);

    fireEvent.change(container.querySelector("#email")!, { target: { value: "rina.utami@demo.athera.local" } });
    fireEvent.change(container.querySelector("#password")!, { target: { value: "password" } });
    fireEvent.submit(container.querySelector("form")!);

    await waitFor(() => expect(mocks.replace).toHaveBeenCalledWith("/"));
  });
});
