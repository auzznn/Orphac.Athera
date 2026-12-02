import { fireEvent, render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import { ConsolidationPanel } from "@/components/ConsolidationPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const api = vi.hoisted(() => ({ setup: vi.fn(), list: vi.fn(), preview: vi.fn() }));
vi.mock("@/lib/api/client", () => ({ consolidationApi: () => api }));

it("keeps maker actions available when register access is denied and shows reconciliation blockers", async () => {
  api.setup.mockResolvedValue({ currency: "IDR", members: [{ entityId: "root", name: "Parent", currency: "IDR", parentEntityId: null }] });
  api.list.mockRejectedValue({ detail: "Register access denied" });
  api.preview.mockRejectedValueOnce({ detail: "Reciprocal balances do not agree" }).mockResolvedValueOnce({
    currency: "IDR", members: [], trialBalance: [], attribution: [], eliminationEntries: [],
    statements: { assets: "99999999999999.9999", liabilities: 0, parentEquity: 90, nciEquity: 10, translationReserve: 5,
      revenue: 12, expense: 2, profit: 10, parentProfit: 8, nciProfit: 2, trialBalanceDebit: 100, trialBalanceCredit: 100 },
  });
  render(<LocaleProvider><ConsolidationPanel tenantId="tenant" entityId="root" actor="maker"
    permissions={["finance.read", "finance.config.manage"]} /></LocaleProvider>);
  expect(await screen.findByText("Register access denied")).toBeInTheDocument();
  const preview = await screen.findByRole("button", { name: /Preview consolidation|Pratinjau konsolidasi/ });
  fireEvent.click(preview);
  expect(await screen.findByText("Reciprocal balances do not agree")).toBeInTheDocument();
  expect(screen.getByRole("button", { name: /Prepare package|Siapkan paket/ })).toBeDisabled();
  fireEvent.click(preview);
  expect(await screen.findByRole("heading", { name: /Consolidated statements|Laporan konsolidasian/ })).toBeInTheDocument();
  expect(screen.getByText(/CTA in OCI|CTA pada OCI/)).toBeInTheDocument();
  expect(screen.getByText(/99[.,]999[.,]999[.,]999[.,]999[.,]9999/)).toBeInTheDocument();
  expect(screen.getByRole("button", { name: /Prepare package|Siapkan paket/ })).toBeEnabled();
  expect(screen.queryByRole("button", { name: /Publish group close|Terbitkan tutup buku grup/ })).not.toBeInTheDocument();
});
