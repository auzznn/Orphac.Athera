import { fireEvent, render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import { ConsolidationPanel } from "@/components/ConsolidationPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const api = vi.hoisted(() => ({ setup: vi.fn(), list: vi.fn(), preview: vi.fn(), accounts: vi.fn() }));
vi.mock("@/lib/api/client", () => ({ consolidationApi: () => api, fetchGlAccounts: api.accounts }));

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

it("previews a single acquisition that cancels capital and retained earnings exactly", async () => {
  api.setup.mockResolvedValue({ currency: "IDR", members: [
    { entityId: "root", name: "Parent", currency: "IDR", parentEntityId: null },
    { entityId: "child", name: "Child", currency: "IDR", parentEntityId: "root" },
  ] });
  api.accounts.mockImplementation(async (_tenant, entity) => ({ items: entity === "root"
    ? [{ accountId: "investment", name: "Investment", accountType: "ASSET", accountCategory: "GENERAL" }]
    : [{ accountId: "capital", name: "Capital", accountType: "EQUITY" },
       { accountId: "earnings", name: "Retained earnings", accountType: "EQUITY" }] }));
  api.preview.mockClear().mockResolvedValue(undefined);
  render(<LocaleProvider><ConsolidationPanel tenantId="tenant" entityId="root" actor="maker"
    permissions={["finance.config.manage"]} /></LocaleProvider>);
  await screen.findByRole("option", { name: /Investment/ });
  const change = (name: RegExp, value: string) => fireEvent.change(screen.getByLabelText(name), { target: { value } });
  change(/Direct ownership|Kepemilikan langsung/, "80");
  change(/Ownership evidence|Bukti kepemilikan/, "Share register");
  change(/^Subsidiary equity account|^Akun ekuitas anak$/, "capital");
  change(/Parent investment account|Akun investasi induk/, "investment");
  change(/Acquisition amount|Jumlah akuisisi/, "9007199254740.0001");
  change(/Acquisition evidence|Bukti akuisisi/, "Purchase evidence");
  fireEvent.click(screen.getByRole("button", { name: /Add subsidiary equity line|Tambah baris ekuitas anak/ }));
  change(/Additional subsidiary equity account|Akun ekuitas anak tambahan/, "earnings");
  change(/^Amount$|^Jumlah$/, "0.0002");
  fireEvent.submit(screen.getByRole("button", { name: /Preview consolidation|Pratinjau konsolidasi/ }).closest("form")!);
  expect(api.preview).toHaveBeenCalledWith(expect.objectContaining({ acquisitionEntries: [
    { reference: "ACQUISITION:child", evidence: "Purchase evidence", lines: [
      { entityId: "child", accountId: "capital", groupEquityCode: null, debit: "9007199254740.0001", credit: "0" },
      { entityId: "child", accountId: "earnings", groupEquityCode: null, debit: "0.0002", credit: "0" },
      { entityId: "root", accountId: "investment", groupEquityCode: null, debit: "0", credit: "9007199254740.0003" },
    ] },
  ] }));
});
