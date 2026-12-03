import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import { AccountingBooksPanel } from "@/components/AccountingBooksPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const api = vi.hoisted(() => ({ list: vi.fn(), periods: vi.fn(), create: vi.fn(), transition: vi.fn() }));
vi.mock("@/lib/api/client", () => ({ accountingBookApi: () => api }));

it("lets a period-only approver close a selected book without exposing journal actions", async () => {
  api.list.mockResolvedValue({ items: [{ bookId: "fiscal", code: "FISCAL", name: "Fiscal corrections" }] });
  api.periods.mockResolvedValueOnce({ items: [{ periodId: "dec", periodCode: "2026-12", status: "OPEN" }] })
    .mockResolvedValue({ items: [{ periodId: "dec", periodCode: "2026-12", status: "CLOSED", closeNote: "Reviewed" }] });
  api.transition.mockResolvedValue({});
  const openJournals = vi.fn();
  render(<LocaleProvider><AccountingBooksPanel tenantId="tenant" entityId="entity"
    permissions={["finance.period.approve"]} onOpenJournals={openJournals} /></LocaleProvider>);
  await screen.findByRole("option", { name: /FISCAL/ });
  fireEvent.change(screen.getByRole("combobox", { name: /Accounting book|Buku akuntansi/ }), { target: { value: "fiscal" } });
  const close = await screen.findByRole("button", { name: /Close book period|Tutup periode buku/ });
  expect(close).toBeDisabled();
  fireEvent.change(screen.getByRole("textbox", { name: /Reason|Alasan/ }), { target: { value: "Reviewed" } });
  fireEvent.click(close);
  await waitFor(() => expect(api.transition).toHaveBeenCalledWith("fiscal", "dec", "close", "Reviewed"));
  expect(await screen.findByRole("button", { name: /Reopen book period|Buka kembali periode buku/ })).toBeDisabled();
  expect(screen.getByText(/Reviewed/)).toBeInTheDocument();
  expect(screen.queryByRole("button", { name: /Open journal workspace|Buka ruang kerja jurnal/ })).not.toBeInTheDocument();
});

it("keeps the create action available when the book list request fails", async () => {
  api.list.mockRejectedValue({ detail: "Register unavailable" });
  render(<LocaleProvider><AccountingBooksPanel tenantId="tenant" entityId="entity"
    permissions={["finance.config.manage"]} onOpenJournals={vi.fn()} /></LocaleProvider>);
  expect(await screen.findByRole("alert")).toHaveTextContent("Register unavailable");
  expect(screen.getByRole("button", { name: /Create adjustment book|Buat buku penyesuaian/ })).toBeEnabled();
});
