import { fireEvent, render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import { IntercompanyPanel } from "@/components/IntercompanyPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mocks = vi.hoisted(() => ({
  list: vi.fn(), fetchTenantEntities: vi.fn(), fetchGlAccounts: vi.fn(), listDimensions: vi.fn(),
}));
vi.mock("@/lib/api/client", () => ({
  intercompanyApi: () => ({ list: mocks.list }),
  fetchTenantEntities: mocks.fetchTenantEntities,
  fetchGlAccounts: mocks.fetchGlAccounts,
  dimensionsApi: () => ({ list: mocks.listDimensions }),
}));

it("allows an authorized maker to start a request without register read access", async () => {
  mocks.list.mockRejectedValue({ status: 403, detail: "Register access denied" });
  mocks.fetchTenantEntities.mockResolvedValue({ entities: [
    { legalEntityId: "maker-entity", permissions: ["finance.journal.post"] },
  ] });
  render(<LocaleProvider><IntercompanyPanel tenantId="tenant" entityId="maker-entity" actor="maker" currency="IDR" /></LocaleProvider>);
  expect(await screen.findByRole("button", { name: /Siapkan pasangan jurnal|Prepare journal pair/ })).toBeEnabled();
  expect(screen.queryByText(/Memuat register|Loading register/)).not.toBeInTheDocument();
});

it("requires a department only for the selected P&L offset where policy requires it", async () => {
  mocks.list.mockResolvedValue({ journals: [], hierarchy: [], orders: [] });
  mocks.fetchTenantEntities.mockResolvedValue({ entities: ["maker-entity", "other-entity"].map((id) => ({
    legalEntityId: id, code: id, name: id, permissions: ["finance.journal.post"],
  })) });
  mocks.fetchGlAccounts.mockResolvedValue({ items: [
    { accountId: "rev", accountType: "REVENUE", accountCategory: "SALES_REVENUE", allowPosting: true, status: "ACTIVE" },
    { accountId: "asset", accountType: "ASSET", accountCategory: "GENERAL", allowPosting: true, status: "ACTIVE" },
  ] });
  mocks.listDimensions.mockResolvedValue({ requireDepartmentOnPnl: true, items: [] });
  render(<LocaleProvider><IntercompanyPanel tenantId="tenant" entityId="maker-entity" actor="maker" currency="IDR" /></LocaleProvider>);
  fireEvent.click(await screen.findByRole("button", { name: /Siapkan pasangan jurnal|Prepare journal pair/ }));
  fireEvent.change(screen.getByLabelText(/Perusahaan lawan transaksi|Counterparty company/), { target: { value: "other-entity" } });
  const offset = await screen.findByLabelText(/Akun lawan perusahaan aktif|Active-company offset account/);
  const department = screen.getByLabelText(/Departemen perusahaan aktif|Active-company department/);
  fireEvent.change(offset, { target: { value: "rev" } });
  expect(department).toBeRequired();
  fireEvent.change(offset, { target: { value: "asset" } });
  expect(department).not.toBeRequired();
});

it("shows the order references and pinned revisions for a linked pair", async () => {
  mocks.fetchTenantEntities.mockResolvedValue({ entities: [] });
  mocks.list.mockResolvedValue({ journals: [], hierarchy: [], orders: [{
    pairId: "pair", purchaseOrderNumber: "PO-2026-0001", purchaseRevisionNumber: 2,
    salesOrderNumber: "SO-2026-0007", salesRevisionNumber: 3,
  }] });
  render(<LocaleProvider><IntercompanyPanel tenantId="tenant" entityId="buyer" actor="maker" currency="IDR" /></LocaleProvider>);
  expect(await screen.findByText(/PO-2026-0001 · (Versi|Version|Revisi|Revision) 2/)).toBeVisible();
  expect(screen.getByText(/SO-2026-0007 · (Versi|Version|Revisi|Revision) 3/)).toBeVisible();
});
