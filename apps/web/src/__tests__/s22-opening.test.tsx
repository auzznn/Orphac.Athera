import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { expect, it, vi } from "vitest";
import { OpeningBalances } from "@/components/OpeningBalances";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const api = vi.hoisted(() => ({
  runs: vi.fn(), status: vi.fn(), run: vi.fn(), choices: vi.fn(), save: vi.fn(),
}));
vi.mock("@/lib/api/client", () => ({ openingApi: () => api }));

it("keeps the gate blocked and preserves exact entered amounts when replacing a draft", async () => {
  const run = { runId: "run", area: "GL", status: "DRAFT", createdByUserId: "preparer" };
  api.runs.mockResolvedValue([run]);
  api.status.mockResolvedValue({ operationalStatus: "CUTOVER", taxCodes: [], gate: {
    canGoLive: false, matchPolicyReviewed: true, equityResidual: 0, reconciliations: [], blockingReasons: ["Draft open"],
  } });
  api.run.mockResolvedValue({ run, lines: [] });
  api.choices.mockResolvedValue({ partners: [], warehouses: [], receipts: [], items: [] });
  render(<LocaleProvider><OpeningBalances tenantId="t" entityId="e" actor="preparer"
    permissions={["finance.opening.prepare", "finance.opening.approve"]} accounts={[]} /></LocaleProvider>);
  expect(await screen.findByText("Draft open")).toBeVisible();
  expect(screen.getByRole("button", { name: /Aktifkan operasi|Go live/ })).toBeDisabled();
  fireEvent.change(screen.getByLabelText(/^Dokumen$|^Run$/), { target: { value: "run" } });
  fireEvent.change(await screen.findByLabelText("Debit (Rp)"), { target: { value: "11223344556677.89" } });
  expect(screen.getByRole("button", { name: /^Ajukan$|^Submit$/ })).toBeDisabled();
  fireEvent.click(screen.getByRole("button", { name: /Simpan baris|Save lines/ }));
  await waitFor(() => expect(api.save).toHaveBeenCalledWith("run", [expect.objectContaining({ debitAmount: "11223344556677.89" })]));
});
