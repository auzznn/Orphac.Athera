import React from "react";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import { AskAtheraProvider, usePublishAskAtheraRecord } from "@/components/assistant/AskAtheraProvider";
import { AskAtheraButton } from "@/components/assistant/AskAtheraButton";
import { AskAtheraPanel, evidenceHref } from "@/components/assistant/AskAtheraPanel";
import { SessionUserContext } from "@/components/sessionUser";

const tenantId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const entityId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const poId = "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb";
const soId = "cccccccc-cccc-cccc-cccc-cccccccccccc";

const dockedState = vi.hoisted(() => ({ value: false }));

const sessionUser = {
  userId: "11111111-1111-1111-1111-111111111102",
  email: "budi.santoso@demo.athera.local",
  displayName: "Budi Santoso",
  preferredLocale: "en-US",
  lastSignedInAtUtc: null,
  workspaceAccessStatus: "ACTIVE_WORKSPACES",
  authorizedWorkspaceCount: 1,
  mfaEnabled: false,
};


const apiMock = vi.hoisted(() => ({
  status: vi.fn(),
  startRun: vi.fn(),
  thread: vi.fn(),
}));

vi.mock("@/lib/api/assistant", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/assistant")>("@/lib/api/assistant");
  return {
    ...actual,
    assistantApi: () => apiMock,
  };
});

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn(), replace: vi.fn(), refresh: vi.fn() }),
}));

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return { ...actual, ensureCsrfToken: vi.fn(async () => "csrf") };
});

function RecordProbe() {
  usePublishAskAtheraRecord({ recordType: "PURCHASE_ORDER", recordId: poId, number: "PO-2026-0001" });
  return null;
}

function Harness({ entity = entityId, entityName = "PT Nusantara Distribusi Jakarta", publish = false, compact = false }: { entity?: string | null; entityName?: string; publish?: boolean; compact?: boolean }) {
  return (
    <LocaleProvider>
      <SessionUserContext.Provider value={sessionUser}>
        <AskAtheraProvider tenantId={tenantId} entityId={entity} entityName={entityName}>
          {publish ? <RecordProbe /> : null}
          <AskAtheraButton compact={compact} />
          <AskAtheraPanel />
        </AskAtheraProvider>
      </SessionUserContext.Provider>
    </LocaleProvider>
  );
}

async function renderEnabled() {
  render(<Harness />);
  const button = await screen.findByRole("button", { name: "Tanya Athera" });
  fireEvent.click(button);
  return button;
}

async function sendQuestion(text = "Pesanan pembelian mana yang masih terbuka?") {
  const composer = await screen.findByLabelText("Pertanyaan Anda");
  fireEvent.change(composer, { target: { value: text } });
  fireEvent.keyDown(composer, { key: "Enter" });
}

beforeEach(() => {
  dockedState.value = false;
  Object.defineProperty(window, "matchMedia", {
    writable: true,
    value: vi.fn().mockImplementation(() => ({ matches: dockedState.value, addEventListener: vi.fn(), removeEventListener: vi.fn() })),
  });
  window.sessionStorage.clear();
  window.localStorage.setItem("athera.locale", "id-ID");
  apiMock.status.mockReset().mockResolvedValue({ enabled: true, canUse: true });
  apiMock.startRun.mockReset();
  apiMock.thread.mockReset();
});

describe("S43 Ask Athera panel", () => {
  it("hides the button when disabled, unauthorized, or outside an entity", async () => {
    apiMock.status.mockResolvedValue({ enabled: false, canUse: true });
    const first = render(<Harness />);
    await waitFor(() => expect(apiMock.status).toHaveBeenCalled());
    expect(screen.queryByRole("button", { name: "Tanya Athera" })).not.toBeInTheDocument();
    first.unmount();

    apiMock.status.mockResolvedValue({ enabled: true, canUse: false });
    const second = render(<Harness />);
    await waitFor(() => expect(apiMock.status).toHaveBeenCalledTimes(2));
    expect(screen.queryByRole("button", { name: "Tanya Athera" })).not.toBeInTheDocument();
    second.unmount();

    render(<Harness entity={null} />);
    expect(screen.queryByRole("button", { name: "Tanya Athera" })).not.toBeInTheDocument();
  });

  it("uses a cobalt trigger without the point and a visible short compact label", async () => {
    window.localStorage.setItem("athera.locale", "en-US");
    const { unmount } = render(<Harness />);
    const button = await screen.findByRole("button", { name: "Ask Athera" });
    expect(button.className).toContain("bg-accent-fill");
    expect(button.querySelector(".inline-block.rounded-full")).toBeNull();
    unmount();

    render(<Harness compact />);
    const compactButton = await screen.findByRole("button", { name: "Ask Athera" });
    expect(screen.getByText("Ask")).toBeVisible();
    expect(compactButton).toHaveAttribute("aria-label", "Ask Athera");
    expect(compactButton.className).toContain("h-9");
  });

  it("opens, focuses the composer, sends record selectors only, and renders answer plus evidence hrefs", async () => {
    let resolveRun: ((value: unknown) => void) | undefined;
    apiMock.startRun.mockImplementation(
      () =>
        new Promise((resolve) => {
          resolveRun = resolve;
        }),
    );
    await renderEnabled();
    const composer = await screen.findByLabelText("Pertanyaan Anda");
    expect(composer).toHaveFocus();
    await sendQuestion();
    expect(screen.getByText("Pesanan pembelian mana yang masih terbuka?")).toBeInTheDocument();
    expect(screen.getByRole("status")).toHaveTextContent("Athera sedang membaca catatan");
    resolveRun?.({
      runId: "dddddddd-dddd-dddd-dddd-dddddddddddd",
      threadId: "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
      answer: "Fake model: found\nDua baris.",
      citations: [
        { recordType: "PURCHASE_ORDER", recordId: poId, number: "PO-2026-0001", label: "Sumber Makmur" },
        { recordType: "SALES_ORDER", recordId: soId, number: "SO-2026-0001", label: "Customer" },
      ],
    });
    expect(await screen.findByText(/Fake model: found/)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /PO-2026-0001/ })).toHaveAttribute(
      "href",
      `/w/${tenantId}/${entityId}/procurement?open=${poId}`,
    );
    expect(screen.getByRole("link", { name: /SO-2026-0001/ })).toHaveAttribute(
      "href",
      `/w/${tenantId}/${entityId}/sales-orders?open=${soId}`,
    );
    const body = apiMock.startRun.mock.calls[0][0];
    expect(body).not.toHaveProperty("context.number");
    expect(body.context).toBeNull();
    expect(window.sessionStorage.getItem(`athera.assistant.thread.${tenantId}.${entityId}`)).toBe(
      "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
    );
  });

  it("sends recordType and recordId selectors without the record number", async () => {
    apiMock.startRun.mockResolvedValue({ runId: "dddddddd-dddd-dddd-dddd-dddddddddddd", threadId: "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee", answer: "ok", citations: [] });
    render(<Harness publish />);
    fireEvent.click(await screen.findByRole("button", { name: "Tanya Athera" }));
    expect((await screen.findAllByText("PO-2026-0001")).length).toBeGreaterThan(0);
    await sendQuestion("context question");
    await waitFor(() => expect(apiMock.startRun).toHaveBeenCalled());
    expect(apiMock.startRun.mock.calls[0][0].context).toEqual({ recordType: "PURCHASE_ORDER", recordId: poId });
    expect(apiMock.startRun.mock.calls[0][0].context).not.toHaveProperty("number");
  });

  it("suggestion click sends immediately, Enter sends, and Shift+Enter does not", async () => {
    apiMock.startRun.mockResolvedValue({ runId: "dddddddd-dddd-dddd-dddd-dddddddddddd", threadId: "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee", answer: "ok", citations: [] });
    await renderEnabled();
    fireEvent.click(screen.getByRole("button", { name: "Pesanan pembelian mana yang masih terbuka?" }));
    await waitFor(() => expect(apiMock.startRun).toHaveBeenCalledTimes(1));
    expect(apiMock.startRun.mock.calls[0][0].message).toBe("Pesanan pembelian mana yang masih terbuka?");
    const composer = screen.getByLabelText("Pertanyaan Anda");
    fireEvent.change(composer, { target: { value: "typed question" } });
    fireEvent.keyDown(composer, { key: "Enter", shiftKey: true });
    expect(apiMock.startRun).toHaveBeenCalledTimes(1);
    fireEvent.keyDown(composer, { key: "Enter" });
    await waitFor(() => expect(apiMock.startRun).toHaveBeenCalledTimes(2));
  });

  it("maps retryable and non-retryable errors and transparently retries a missing thread once", async () => {
    apiMock.startRun
      .mockRejectedValueOnce({ status: 409, errorCode: "assistant_run_in_progress" })
      .mockRejectedValueOnce({ status: 404, errorCode: "assistant_thread_not_found" })
      .mockResolvedValueOnce({ runId: "dddddddd-dddd-dddd-dddd-dddddddddddd", threadId: "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee", answer: "ok", citations: [] });
    await renderEnabled();
    await sendQuestion("first");
    expect(await screen.findByRole("alert")).toHaveTextContent("Athera masih menjawab");
    fireEvent.click(screen.getByRole("button", { name: "Tanya lagi" }));
    expect(await screen.findByText("ok")).toBeInTheDocument();
    expect(apiMock.startRun).toHaveBeenCalledTimes(3);
    expect(apiMock.startRun.mock.calls[2][0].threadId).toBeNull();
  });

  it.each([
    [{ status: 422, errorCode: "assistant_step_limit" }, "lebih banyak"],
    [{ status: 503, errorCode: "assistant_disabled" }, "belum disiapkan"],
    [{ status: 503, errorCode: "other" }, "sedang tidak tersedia"],
    [{ status: 400, errorCode: "bad" }, "hingga 4.000 karakter"],
  ])("maps error %o", async (problem, text) => {
    apiMock.startRun.mockRejectedValue(problem);
    await renderEnabled();
    await sendQuestion("question");
    expect(await screen.findByRole("alert")).toHaveTextContent(String(text));
  });

  it("noAccess refetches status and removes the button", async () => {
    apiMock.status.mockResolvedValueOnce({ enabled: true, canUse: true }).mockResolvedValueOnce({ enabled: true, canUse: false });
    apiMock.startRun.mockRejectedValue({ status: 403, errorCode: "insufficient_entity_permission" });
    const button = await renderEnabled();
    await sendQuestion("question");
    await waitFor(() => expect(button).not.toBeInTheDocument());
    expect(apiMock.status).toHaveBeenCalledTimes(2);
  });

  it("maps revoked access while the panel remains open", async () => {
    apiMock.startRun.mockRejectedValue({ status: 403, errorCode: "insufficient_entity_permission" });
    await renderEnabled();
    await sendQuestion("question");
    expect(await screen.findByRole("alert")).toHaveTextContent("tidak lagi memiliki akses");
    expect(screen.queryByRole("button", { name: "Tanya lagi" })).not.toBeInTheDocument();
  });

  it("restores a stored thread and clears conversation on entity switch", async () => {
    window.sessionStorage.setItem(`athera.assistant.thread.${tenantId}.${entityId}`, "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    apiMock.thread.mockResolvedValue({
      threadId: "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee",
      turns: [{ runId: "dddddddd-dddd-dddd-dddd-dddddddddddd", status: "COMPLETED", question: "old q", answer: "old a", citations: [], errorCode: null, startedAtUtc: "", completedAtUtc: "" }],
    });
    const { rerender } = render(<Harness />);
    expect(await screen.findByRole("button", { name: "Tanya Athera" })).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Tanya Athera" }));
    expect(await screen.findByText("old q")).toBeInTheDocument();
    expect(screen.getByText("old a")).toBeInTheDocument();
    rerender(<Harness entity="ffffffff-ffff-ffff-ffff-ffffffffffff" entityName="Other entity" />);
    await waitFor(() => expect(screen.queryByText("old q")).not.toBeInTheDocument());
  });

  it("uses dialog semantics and body scroll lock only when not docked", async () => {
    await renderEnabled();
    const panel = document.getElementById("ask-athera-panel");
    expect(panel).toHaveAttribute("role", "dialog");
    expect(document.body.style.overflow).toBe("hidden");
    fireEvent.click(screen.getByRole("button", { name: "Tutup Tanya Athera" }));
    expect(document.body.style.overflow).toBe("");
  });

  it("omits dialog semantics when docked", async () => {
    dockedState.value = true;
    await renderEnabled();
    expect(document.getElementById("ask-athera-panel")).not.toHaveAttribute("role");
    expect(document.body.style.overflow).toBe("");
  });

  it("closes after evidence navigation only when not docked and returns focus to the trigger", async () => {
    apiMock.startRun.mockResolvedValue({ runId: "dddddddd-dddd-dddd-dddd-dddddddddddd", threadId: "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee", answer: "ok", citations: [{ recordType: "PURCHASE_ORDER", recordId: poId, number: "PO-1", label: "Supplier" }] });
    const button = await renderEnabled();
    fireEvent.click(screen.getByRole("button", { name: "Tutup Tanya Athera" }));
    await waitFor(() => expect(button).toHaveFocus());
    fireEvent.click(button);
    await sendQuestion("q");
    const link = await screen.findByRole("link", { name: /PO-1/ });
    fireEvent.click(link);
    await waitFor(() => expect(document.getElementById("ask-athera-panel")).not.toBeInTheDocument());
  });

  it("keeps evidence navigation open when docked", async () => {
    dockedState.value = true;
    apiMock.startRun.mockResolvedValue({ runId: "dddddddd-dddd-dddd-dddd-dddddddddddd", threadId: "eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee", answer: "ok", citations: [{ recordType: "PURCHASE_ORDER", recordId: poId, number: "PO-1", label: "Supplier" }] });
    await renderEnabled();
    await sendQuestion("q");
    fireEvent.click(await screen.findByRole("link", { name: /PO-1/ }));
    expect(document.getElementById("ask-athera-panel")).toBeInTheDocument();
  });

  it("renders entity and published-record chips", async () => {
    render(<Harness publish />);
    fireEvent.click(await screen.findByRole("button", { name: "Tanya Athera" }));
    expect(await screen.findByText("PT Nusantara Distribusi Jakarta")).toBeInTheDocument();
    expect(screen.getAllByText("PO-2026-0001").length).toBeGreaterThan(0);
  });

  it("renders English strings when locale is en-US", async () => {
    window.localStorage.setItem("athera.locale", "en-US");
    render(<Harness />);
    const button = await screen.findByRole("button", { name: "Ask Athera" });
    fireEvent.click(button);
    expect(await screen.findByLabelText("Your question")).toBeInTheDocument();
    expect(screen.getByText(/I'm your personal assistant for/)).toBeInTheDocument();
    expect(screen.getByText("Hi Budi, how can I help today?")).toBeInTheDocument();
  });
});

describe("evidenceHref", () => {
  it("maps the new citation record types to their module pages", () => {
    const base = "/w/t/e";
    const citation = (recordType: string) => ({ recordType, recordId: "abc-123" });
    expect(evidenceHref(base, citation("SUPPLIER_BILL"))).toBe("/w/t/e/payables");
    expect(evidenceHref(base, citation("SUPPLIER_PAYMENT"))).toBe("/w/t/e/payments");
    expect(evidenceHref(base, citation("SUPPLIER_RETURN"))).toBe("/w/t/e/returns");
    expect(evidenceHref(base, citation("CUSTOMER_INVOICE"))).toBe("/w/t/e/billing");
    expect(evidenceHref(base, citation("JOURNAL"))).toBe("/w/t/e/finance");
  });

  it("has labels for the new record types in both locales", async () => {
    const { ASSISTANT_MESSAGES } = await import("@/lib/i18n/assistantMessages");
    for (const locale of ["en-US", "id-ID"] as const) {
      const types = ASSISTANT_MESSAGES[locale].recordTypes;
      expect(types.SUPPLIER_BILL).toBeTruthy();
      expect(types.SUPPLIER_PAYMENT).toBeTruthy();
      expect(types.SUPPLIER_RETURN).toBeTruthy();
      expect(types.CUSTOMER_INVOICE).toBeTruthy();
      expect(types.JOURNAL).toBeTruthy();
    }
    expect(ASSISTANT_MESSAGES["en-US"].recordTypes.SUPPLIER_BILL).toBe("Supplier bill");
    expect(ASSISTANT_MESSAGES["id-ID"].recordTypes.SUPPLIER_BILL).toBe("Tagihan pemasok");
  });
});
