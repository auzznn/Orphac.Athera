import React from "react";
import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import LoginPage from "@/app/login/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import { formatIdr, formatJakartaDateTime } from "@/lib/i18n/messages";
import { loginWithPassword } from "@/lib/api/client";

vi.mock("next/navigation", () => ({
  useRouter: () => ({
    replace: vi.fn(),
    refresh: vi.fn(),
    push: vi.fn(),
  }),
}));

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return {
    ...actual,
    ensureCsrfToken: vi.fn().mockResolvedValue("mock-csrf-token"),
    loginWithPassword: vi.fn(),
  };
});

describe("S00 Formatting and Login UI", () => {
  it("formats IDR amounts and Jakarta timestamps deterministically", () => {
    const idr = formatIdr(2750000);
    expect(idr).toContain("2.750.000");

    expect(formatJakartaDateTime(null, "id-ID")).toBe("—");
    const ts = formatJakartaDateTime("2026-11-18T00:00:00Z", "id-ID");
    expect(ts).not.toBe("—");
  });

  it("defaults login copy to English without a language toggle and validates empty submit", () => {
    window.localStorage.clear();
    render(
      <LocaleProvider>
        <LoginPage />
      </LocaleProvider>,
    );

    expect(screen.getByRole("heading", { level: 1 })).toHaveTextContent("Sign in to operations");
    expect(screen.getByRole("button", { name: "Sign in to Athera" })).toBeInTheDocument();
    expect(screen.queryByRole("group", { name: /language|bahasa/i })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /^English$/ })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /^Bahasa Indonesia$/ })).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Sign in to Athera" }));
    expect(screen.getByRole("alert")).toHaveTextContent("Enter both email and password before signing in.");
  });

  it("uses a stored Indonesian locale for login copy", () => {
    window.localStorage.setItem("athera.locale", "id-ID");
    render(
      <LocaleProvider>
        <LoginPage />
      </LocaleProvider>,
    );

    expect(screen.getByRole("heading", { level: 1 })).toHaveTextContent("Masuk ke sistem operasional");
  });

  it("shows the generic invalid-credentials message", async () => {
    window.localStorage.clear();
    vi.mocked(loginWithPassword).mockRejectedValueOnce({ errorCode: "invalid_credentials" });
    const { container } = render(
      <LocaleProvider>
        <LoginPage />
      </LocaleProvider>,
    );

    fireEvent.change(container.querySelector("#email")!, { target: { value: "user@example.invalid" } });
    fireEvent.change(container.querySelector("#password")!, { target: { value: "wrong-password" } });
    fireEvent.click(screen.getByRole("button", { name: "Sign in to Athera" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "The email or password is incorrect, or sign-in is temporarily paused after repeated attempts. Wait a few minutes and try again.",
    );
  });

  it("shows the Indonesian rate-limit message", async () => {
    window.localStorage.setItem("athera.locale", "id-ID");
    vi.mocked(loginWithPassword).mockRejectedValueOnce({ errorCode: "login_rate_limited" });
    const { container } = render(
      <LocaleProvider>
        <LoginPage />
      </LocaleProvider>,
    );

    fireEvent.change(container.querySelector("#email")!, { target: { value: "user@example.invalid" } });
    fireEvent.change(container.querySelector("#password")!, { target: { value: "password" } });
    fireEvent.click(screen.getByRole("button", { name: "Masuk ke Athera" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Terlalu banyak percobaan masuk. Tunggu sebentar lalu coba lagi.",
    );
  });
});
