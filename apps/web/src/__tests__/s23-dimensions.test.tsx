import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { DimensionsPanel } from "@/components/DimensionsPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mockApi = vi.hoisted(() => ({
  list: vi.fn(),
  create: vi.fn(),
  update: vi.fn(),
  setPolicy: vi.fn(),
}));

vi.mock("@/lib/api/client", () => ({
  dimensionsApi: () => mockApi,
}));

describe("S23 DimensionsPanel", () => {
  it("lists dimensions, creates a department, and toggles mandatory P&L department policy", async () => {
    mockApi.list.mockResolvedValue({
      canManage: true,
      requireDepartmentOnPnl: false,
      items: [
        {
          dimensionValueId: "dim-1",
          dimensionType: "DEPARTMENT",
          code: "OPS",
          name: "Operations",
          entityScope: "ALL_ENTITIES",
          status: "ACTIVE",
          isEligibleForCurrentEntity: true,
          updatedAtUtc: "2026-12-01T00:00:00Z",
        },
      ],
    });
    mockApi.create.mockResolvedValue({});
    mockApi.setPolicy.mockResolvedValue({});

    render(
      <LocaleProvider>
        <DimensionsPanel tenantId="t-1" entityId="e-1" />
      </LocaleProvider>,
    );

    expect(await screen.findByText("OPS")).toBeVisible();

    fireEvent.change(screen.getByLabelText(/Kode|Code/), { target: { value: "SALES" } });
    fireEvent.change(screen.getByLabelText(/Nama|Name/), { target: { value: "Sales" } });
    fireEvent.click(screen.getByRole("button", { name: /Tambah Dimensi|Add Dimension/ }));

    await waitFor(() =>
      expect(mockApi.create).toHaveBeenCalledWith({
        dimensionType: "DEPARTMENT",
        code: "SALES",
        name: "Sales",
        entityScope: "ALL_ENTITIES",
        isEligibleForCurrentEntity: true,
      }),
    );

    fireEvent.click(screen.getByRole("checkbox"));
    await waitFor(() => expect(mockApi.setPolicy).toHaveBeenCalledWith(true));
  });
});
