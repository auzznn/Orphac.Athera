import { render, screen } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import { IntercompanyPanel } from "@/components/IntercompanyPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mocks = vi.hoisted(() => ({ list: vi.fn(), fetchTenantEntities: vi.fn() }));
vi.mock("@/lib/api/client", () => ({
  intercompanyApi: () => ({ list: mocks.list }),
  fetchTenantEntities: mocks.fetchTenantEntities,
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
