import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import LoginPage from "@/app/login/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import { completeMfaLogin, loginWithPassword } from "@/lib/api/client";

const { replace } = vi.hoisted(() => ({ replace: vi.fn() }));
vi.mock("next/navigation", () => ({ useRouter: () => ({ replace, refresh: vi.fn() }) }));
vi.mock("@/lib/api/client", () => ({
  ensureCsrfToken: vi.fn().mockResolvedValue("test"),
  loginWithPassword: vi.fn(),
  completeMfaLogin: vi.fn(),
}));

it("stays on the challenge after a rejected code and navigates only after verified MFA", async () => {
  vi.mocked(loginWithPassword).mockRejectedValue({ errorCode: "mfa_challenge_required" });
  vi.mocked(completeMfaLogin).mockRejectedValueOnce({ errorCode: "mfa_challenge_invalid" })
    .mockResolvedValueOnce({} as Awaited<ReturnType<typeof completeMfaLogin>>);
  const { container } = render(<LocaleProvider><LoginPage /></LocaleProvider>);
  fireEvent.change(container.querySelector("#email")!, { target: { value: "test@example.invalid" } });
  fireEvent.change(container.querySelector("#password")!, { target: { value: "test-password" } });
  fireEvent.submit(container.querySelector("form")!);
  const code = await screen.findByLabelText(/Kode sekali pakai|One-time code/);
  expect(container.querySelector("#password")).toBeNull();
  expect(replace).not.toHaveBeenCalled();
  fireEvent.change(code, { target: { value: "123456" } });
  fireEvent.submit(container.querySelector("form")!);
  await screen.findByRole("alert");
  expect(code).toBeInTheDocument();
  expect(replace).not.toHaveBeenCalled();
  fireEvent.submit(container.querySelector("form")!);
  await waitFor(() => expect(replace).toHaveBeenCalledWith("/"));
});
