import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { InventoryOperationsPanel } from "@/components/InventoryOperationsPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mockApi = vi.hoisted(() => ({
  listAdjustments: vi.fn(),
  approveAdjustment: vi.fn(),
  listCounts: vi.fn(),
  approveCount: vi.fn(),
  listTransferOrders: vi.fn(),
  dispatchTransferOrder: vi.fn(),
  receiveTransferOrder: vi.fn(),
}));

vi.mock("@/lib/api/inventoryOps", () => ({
  inventoryOperationsApi: () => mockApi,
}));

describe("S25 InventoryOperationsPanel", () => {
  it("lists adjustments, counts, and in-transit transfers and triggers approval/receive", async () => {
    mockApi.listAdjustments.mockResolvedValue([
      { adjustmentId: "adj-1", adjustmentNumber: "ADJ-2026-001", adjustmentKind: "BONUS_GOODS", quantityDelta: 10, valueDelta: 0, status: "SUBMITTED" },
    ]);
    mockApi.listCounts.mockResolvedValue([]);
    mockApi.listTransferOrders.mockResolvedValue([
      { transferOrderId: "trf-1", transferNumber: "TRF-2026-001", quantity: 5, dispatchedCarryingAmount: 200, status: "DISPATCHED" },
    ]);
    mockApi.approveAdjustment.mockResolvedValue({});
    mockApi.receiveTransferOrder.mockResolvedValue({});

    render(<LocaleProvider><InventoryOperationsPanel tenantId="t-1" entityId="e-1" /></LocaleProvider>);
    expect(await screen.findByText(/ADJ-2026-001/)).toBeVisible();
    expect(screen.getByText(/TRF-2026-001/)).toBeVisible();

    fireEvent.click(screen.getByRole("button", { name: /Setujui|Approve/ }));
    await waitFor(() => expect(mockApi.approveAdjustment).toHaveBeenCalledWith("adj-1"));

    fireEvent.click(screen.getByRole("button", { name: /Terima|Receive/ }));
    await waitFor(() => expect(mockApi.receiveTransferOrder).toHaveBeenCalledWith("trf-1", expect.any(String)));
  });
});
