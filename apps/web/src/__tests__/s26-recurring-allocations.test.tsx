import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { RecurringAllocationsPanel } from "@/components/RecurringAllocationsPanel";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";

const mockApi = vi.hoisted(() => ({
  listStatAccounts: vi.fn(),
  listRecurringTemplates: vi.fn(),
  runRecurringTemplate: vi.fn(),
  listAllocations: vi.fn(),
  runAllocation: vi.fn(),
}));

vi.mock("@/lib/api/recurringAllocations", () => ({
  recurringAllocationsApi: () => mockApi,
}));

describe("S26 RecurringAllocationsPanel", () => {
  it("lists recurring templates, allocations, and statistical accounts and triggers runs", async () => {
    mockApi.listRecurringTemplates.mockResolvedValue([
      { templateId: "tpl-1", code: "RENT", name: "Monthly Rent", cadence: "MONTHLY" },
    ]);
    mockApi.listAllocations.mockResolvedValue([
      { scheduleId: "alloc-1", code: "ALLOC-1", name: "Overhead Split", weightMode: "STATISTICAL" },
    ]);
    mockApi.listStatAccounts.mockResolvedValue([
      { statisticalAccountId: "st-1", code: "HC", name: "Headcount", unitLabel: "PEOPLE" },
    ]);
    mockApi.runRecurringTemplate.mockResolvedValue({});
    mockApi.runAllocation.mockResolvedValue({});

    render(<LocaleProvider><RecurringAllocationsPanel tenantId="t-1" entityId="e-1" defaultPeriodId="p-1" /></LocaleProvider>);
    expect(await screen.findByText(/RENT · Monthly Rent/)).toBeVisible();
    expect(screen.getByText(/HC \(PEOPLE\)/)).toBeVisible();

    const runButtons = screen.getAllByRole("button", { name: /Jalankan|Run/ });
    fireEvent.click(runButtons[0]);
    await waitFor(() => expect(mockApi.runRecurringTemplate).toHaveBeenCalledWith("tpl-1", "p-1", expect.any(String)));
  });
});
