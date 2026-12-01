import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { ApCompletenessPanel, ArCompletenessPanel } from "@/components/ApArCompletenessPanels";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mockApi = vi.hoisted(() => ({
  listSupplierAdvances: vi.fn(),
  approveSupplierAdvance: vi.fn(),
  listRefundReceivables: vi.fn(),
  listCustomerAdvances: vi.fn(),
  approveCustomerAdvance: vi.fn(),
  listWriteOffs: vi.fn(),
  approveWriteOff: vi.fn(),
}));

vi.mock("@/lib/api/client", () => ({
  apArCompletenessApi: () => mockApi,
}));

describe("S24 AP/AR Completeness Panels", () => {
  it("renders supplier advances and approves submitted advance", async () => {
    mockApi.listSupplierAdvances.mockResolvedValue([
      { advanceId: "adv-1", advanceNumber: "SADV-2026-001", reference: "DP-1", remainingAmount: 300000, status: "SUBMITTED" },
    ]);
    mockApi.listRefundReceivables.mockResolvedValue([]);
    mockApi.approveSupplierAdvance.mockResolvedValue({});

    render(<LocaleProvider><ApCompletenessPanel tenantId="t-1" entityId="e-1" /></LocaleProvider>);
    expect(await screen.findByText("SADV-2026-001")).toBeVisible();
    fireEvent.click(screen.getByRole("button", { name: /Setujui|Approve/ }));
    await waitFor(() => expect(mockApi.approveSupplierAdvance).toHaveBeenCalledWith("adv-1"));
  });

  it("renders customer advances and AR write-offs and approves write-off", async () => {
    mockApi.listCustomerAdvances.mockResolvedValue([
      { advanceId: "cadv-1", advanceNumber: "CADV-2026-001", reference: "DEP-1", remainingAmount: 150000, status: "OPEN" },
    ]);
    mockApi.listWriteOffs.mockResolvedValue([
      { writeOffId: "wo-1", writeOffNumber: "ARWO-2026-001", reason: "Insolvent", amount: 50000, status: "SUBMITTED" },
    ]);
    mockApi.approveWriteOff.mockResolvedValue({});

    render(<LocaleProvider><ArCompletenessPanel tenantId="t-1" entityId="e-1" /></LocaleProvider>);
    expect(await screen.findByText("CADV-2026-001")).toBeVisible();
    fireEvent.click(screen.getByRole("button", { name: /Setujui|Approve/ }));
    await waitFor(() => expect(mockApi.approveWriteOff).toHaveBeenCalledWith("wo-1"));
  });
});
