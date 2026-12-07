import React from "react";
import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { entityInitials } from "@/lib/entityInitials";
import { CommandPalette } from "@/components/CommandPalette";
import type { WorkspacesResponse } from "@/lib/api/client";

describe("entityInitials", () => {
  it("drops legal-form tokens and takes two word initials", () => {
    expect(entityInitials("PT Contoh Niaga Sejahtera")).toBe("CN");
    expect(entityInitials("CV Samudra Teknik Bandung")).toBe("ST");
    expect(entityInitials("PT. Nusantara Distribusi Jakarta")).toBe("ND");
  });
  it("skips punctuation tokens", () => {
    expect(entityInitials("PT Nusantara · Simulasi Saldo awal")).toBe("NS");
  });
  it("handles single-word names", () => {
    expect(entityInitials("Athera")).toBe("A");
  });
});

const workspaces = {
  totalAuthorizedEntities: 1,
  tenants: [
    {
      tenantId: "t1",
      code: "NUSA",
      name: "Nusantara Group",
      entities: [
        {
          legalEntityId: "e1",
          code: "NUSA-JKT",
          name: "PT Nusantara Distribusi Jakarta",
          functionalCurrencyCode: "IDR",
          permissions: ["procurement.read"],
        },
      ],
    },
  ],
} as unknown as WorkspacesResponse;

const navItems = [
  { key: "overview", href: "/", label: "Overview", active: false },
  { key: "procurement", href: "/w/t1/e1/procurement", label: "Purchase orders", active: false, permitted: true },
  { key: "finance", href: null, label: "Ledger", active: false, permitted: false },
];

const hints = {
  label: "Search or jump to",
  placeholder: "Search pages or companies…",
  groupPages: "Pages",
  groupEntities: "Companies",
  empty: "No results.",
  hints: "↑↓ select · ↵ open · esc close",
};

const pushMock = vi.hoisted(() => vi.fn());
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: pushMock, replace: vi.fn(), refresh: vi.fn() }),
}));

describe("CommandPalette", () => {
  beforeEach(() => {
    pushMock.mockReset();
  });

  it("lists permitted pages only, never locked ones", () => {
    render(<CommandPalette open onClose={() => {}} workspaces={workspaces} navItems={navItems} hints={hints} />);
    expect(screen.getByText("Overview")).toBeInTheDocument();
    expect(screen.getByText("Purchase orders")).toBeInTheDocument();
    expect(screen.queryByText("Ledger")).not.toBeInTheDocument();
  });

  it("lists authorized entities with tenant hints", () => {
    render(<CommandPalette open onClose={() => {}} workspaces={workspaces} navItems={navItems} hints={hints} />);
    expect(screen.getByText("PT Nusantara Distribusi Jakarta")).toBeInTheDocument();
    expect(screen.getByText("NUSA · NUSA-JKT · IDR")).toBeInTheDocument();
  });

  it("Enter navigates to the selected entry and closes", async () => {
    const onClose = vi.fn();
    render(<CommandPalette open onClose={onClose} workspaces={workspaces} navItems={navItems} hints={hints} />);
    const input = screen.getByRole("combobox");
    fireEvent.keyDown(input, { key: "Enter" });
    expect(pushMock).toHaveBeenCalledWith("/");
    expect(onClose).toHaveBeenCalled();
  });

  it("arrow keys move selection and Enter opens that entry", () => {
    render(<CommandPalette open onClose={() => {}} workspaces={workspaces} navItems={navItems} hints={hints} />);
    const input = screen.getByRole("combobox");
    fireEvent.keyDown(input, { key: "ArrowDown" });
    fireEvent.keyDown(input, { key: "Enter" });
    expect(pushMock).toHaveBeenCalledWith("/w/t1/e1/procurement");
  });

  it("filters by query and shows the empty state", () => {
    render(<CommandPalette open onClose={() => {}} workspaces={workspaces} navItems={navItems} hints={hints} />);
    const input = screen.getByRole("combobox");
    fireEvent.change(input, { target: { value: "zzz-no-match" } });
    expect(screen.getByText("No results.")).toBeInTheDocument();
  });

  it("Escape closes and focus returns to the input on open", async () => {
    const onClose = vi.fn();
    render(<CommandPalette open onClose={onClose} workspaces={workspaces} navItems={navItems} hints={hints} />);
    await waitFor(() => expect(screen.getByRole("combobox")).toHaveFocus());
    fireEvent.keyDown(document, { key: "Escape" });
    expect(onClose).toHaveBeenCalled();
  });
});

// ---- Tanya refined-ledger presentation contracts ----
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import { AskAtheraProvider } from "@/components/assistant/AskAtheraProvider";
import { AskAtheraButton } from "@/components/assistant/AskAtheraButton";
import { AskAtheraPanel } from "@/components/assistant/AskAtheraPanel";
import { SessionUserContext } from "@/components/sessionUser";

const tId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";

const sessionUser = {
  userId: "11111111-1111-1111-1111-111111111102",
  email: "budi.santoso@demo.athera.local",
  displayName: "Budi Santoso",
  preferredLocale: "en-US",
  lastSignedInAtUtc: null,
  workspaceAccessStatus: "ACTIVE_WORKSPACES",
  authorizedWorkspaceCount: 1,
  mfaEnabled: false,
  isOperator: false,
};

const eId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";

const apiMock2 = vi.hoisted(() => ({
  status: vi.fn(),
  startRun: vi.fn(),
  thread: vi.fn(),
}));

vi.mock("@/lib/api/assistant", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/assistant")>("@/lib/api/assistant");
  return { ...actual, assistantApi: () => apiMock2 };
});

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return { ...actual, ensureCsrfToken: vi.fn(async () => "csrf") };
});

function TanyaHarness() {
  return (
    <LocaleProvider>
      <SessionUserContext.Provider value={sessionUser}>
        <AskAtheraProvider tenantId={tId} entityId={eId} entityName="PT Nusantara Distribusi Jakarta" permissions={[]}>
          <AskAtheraButton />
          <AskAtheraPanel />
        </AskAtheraProvider>
      </SessionUserContext.Provider>
    </LocaleProvider>
  );
}

describe("Tanya refined-ledger presentation", () => {
  beforeEach(() => {
    Object.defineProperty(window, "matchMedia", {
      writable: true,
      value: vi.fn().mockImplementation(() => ({ matches: false, addEventListener: vi.fn(), removeEventListener: vi.fn() })),
    });
    window.sessionStorage.clear();
    window.localStorage.setItem("athera.locale", "id-ID");
    apiMock2.status.mockReset().mockResolvedValue({ enabled: true, canUse: true });
    apiMock2.startRun.mockReset().mockResolvedValue({ runId: "r1", threadId: "th1", answer: "ok", citations: [] });
    apiMock2.thread.mockReset();
  });

  it("no athera-mark images anywhere in the assistant UI", async () => {
    const { container } = render(<TanyaHarness />);
    fireEvent.click(await screen.findByRole("button", { name: "Tanya Athera" }));
    await screen.findByLabelText("Pertanyaan Anda");
    expect(container.querySelector('img[src*="athera-mark"]')).toBeNull();
  });

  it("waiting dots present while working and absent when idle", async () => {
    let resolveRun: ((v: unknown) => void) | undefined;
    apiMock2.startRun.mockImplementation(() => new Promise((resolve) => { resolveRun = resolve; }));
    const { container } = render(<TanyaHarness />);
    fireEvent.click(await screen.findByRole("button", { name: "Tanya Athera" }));
    const composer = await screen.findByLabelText("Pertanyaan Anda");
    fireEvent.change(composer, { target: { value: "q" } });
    fireEvent.keyDown(composer, { key: "Enter" });
    await waitFor(() => {
      expect(container.querySelector(".athera-waiting-dot")).not.toBeNull();
    });
    resolveRun?.({ runId: "r1", threadId: "th1", answer: "done", citations: [] });
    await waitFor(() => {
      expect(container.querySelector(".athera-waiting-dot")).toBeNull();
    });
  });

  it("waiting dots are static under reduced motion", async () => {
    Object.defineProperty(window, "matchMedia", {
      writable: true,
      value: vi.fn().mockImplementation((query: string) => ({
        matches: query === "(prefers-reduced-motion: reduce)",
        addEventListener: vi.fn(),
        removeEventListener: vi.fn(),
      })),
    });
    apiMock2.startRun.mockImplementation(() => new Promise(() => {}));
    const { container } = render(<TanyaHarness />);
    fireEvent.click(await screen.findByRole("button", { name: "Tanya Athera" }));
    const composer = await screen.findByLabelText("Pertanyaan Anda");
    fireEvent.change(composer, { target: { value: "q" } });
    fireEvent.keyDown(composer, { key: "Enter" });
    await waitFor(() => expect(container.querySelectorAll(".athera-waiting-dot-static")).toHaveLength(3));
    expect(await screen.findByRole("status")).toHaveTextContent("Athera sedang menyiapkan jawaban");
  });

  it("follow-ups capped at 2 after an answer", async () => {
    render(<TanyaHarness />);
    fireEvent.click(await screen.findByRole("button", { name: "Tanya Athera" }));
    const composer = await screen.findByLabelText("Pertanyaan Anda");
    fireEvent.change(composer, { target: { value: "custom question" } });
    fireEvent.keyDown(composer, { key: "Enter" });
    await screen.findByText("ok");
    const pills = screen.getAllByRole("button").filter((el) => {
      const cls = el.className ?? "";
      return cls.includes("rounded-full") && cls.includes("border-line-strong");
    });
    expect(pills.length).toBeLessThanOrEqual(2);
    expect(pills.length).toBeGreaterThan(0);
  });

  it("copy answer is guarded when clipboard API is absent", async () => {
    const clipboard = navigator.clipboard;
    Object.defineProperty(navigator, "clipboard", { value: undefined, configurable: true });
    render(<TanyaHarness />);
    fireEvent.click(await screen.findByRole("button", { name: "Tanya Athera" }));
    const composer = await screen.findByLabelText("Pertanyaan Anda");
    fireEvent.change(composer, { target: { value: "q2" } });
    fireEvent.keyDown(composer, { key: "Enter" });
    await screen.findByText("ok");
    const feed = screen.getByRole("feed", { name: "Pesan obrolan" });
    const answerArticle = within(feed).getAllByRole("article")[1];
    const copyBtn = within(answerArticle).getByRole("button", { name: "Salin" });
    expect(() => fireEvent.click(copyBtn)).not.toThrow();
    Object.defineProperty(navigator, "clipboard", { value: clipboard, configurable: true });
  });
});
