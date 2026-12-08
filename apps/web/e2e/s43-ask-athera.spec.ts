import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S43/screenshots");
const tenantId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const jktId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const sbyId = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa102";
const demoPassword = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";

async function signInAs(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(demoPassword);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
}

async function openPanel(page: Page) {
  await page.locator('[data-testid="ask-athera-button"]:visible').click();
  await expect(page.getByLabel(/Pertanyaan Anda|Your question/)).toBeFocused();
}

test.describe("S43 Ask Athera", () => {
  test.beforeAll(() => fs.mkdirSync(evidenceDir, { recursive: true }));

  test("authorized journey answers with evidence, deep-links the order, and restores after reload", async ({ page }) => {
    await page.setViewportSize({ width: 1440, height: 900 });
    await signInAs(page, "rina.utami@demo.athera.local");
    await page.goto(`/w/${tenantId}/${jktId}/procurement`);
    await expect(page.getByRole("button", { name: /Tanya Athera|Ask Athera/ })).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s43-closed-shell-light-1440.png"), fullPage: false });

    await openPanel(page);
    await expect(page.getByText(/Saya asisten pribadi Anda untuk/)).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s43-empty-id-1440.png"), fullPage: false });

    const composer = page.getByLabel(/Pertanyaan Anda|Your question/);
    await composer.fill("Which purchase orders are still open?");
    await composer.press("Enter");
    await expect(page.locator("#ask-athera-panel").locator("p", { hasText: /Fake model: found/ })).toBeVisible({ timeout: 20_000 });
    const evidence = page.getByRole("link", { name: /PO-\d{4}-\d+/ }).first();
    await expect(evidence).toBeVisible();
    await expect(evidence).toHaveAttribute("href", /procurement\?open=[0-9a-f-]{36}/i);
    await page.screenshot({ path: path.join(evidenceDir, "s43-answer-evidence-light-1440.png"), fullPage: false });

    await evidence.click();
    await expect(page).toHaveURL(/procurement\?open=/);
    await expect(page.locator("#po-detail-sheet")).toBeVisible({ timeout: 10_000 });

    await page.reload();
    await openPanel(page);
    await expect(page.locator("#ask-athera-panel").locator("p", { hasText: "Which purchase orders are still open?" })).toBeVisible();
    await expect(page.locator("#ask-athera-panel").locator("p", { hasText: /Fake model: found/ })).toBeVisible();
    await page.getByRole("button", { name: /Percakapan baru|New conversation/ }).click();
    await expect(page.getByText(/Apa yang sudah diterima untuk pesanan pembelian ini/)).toBeVisible();
    await expect(page.locator("#ask-athera-panel").getByText("PT Nusantara Distribusi Jakarta", { exact: true })).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s43-context-chip-1440.png"), fullPage: false });
  });

  test("sheet breakpoints, dark theme, and service-unavailable error state", async ({ page }) => {
    await signInAs(page, "rina.utami@demo.athera.local");
    await page.goto(`/w/${tenantId}/${jktId}/procurement`);

    // Refined Action: overlay with scrim below 1280, docked without scrim at 1280+
    await page.setViewportSize({ width: 1024, height: 800 });
    await openPanel(page);
    await expect(page.locator(".bg-ink\\/24")).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s43-sheet-scrim-1024.png"), fullPage: false });
    await page.keyboard.press("Escape");

    await page.setViewportSize({ width: 1280, height: 800 });
    await openPanel(page);
    await expect(page.locator(".bg-ink\\/24")).toHaveCount(0);
    await page.screenshot({ path: path.join(evidenceDir, "s43-sheet-docked-1280.png"), fullPage: false });
    // Docked panel does not close on Escape (only the overlay does); toggle the trigger instead
    await page.keyboard.press("Escape");
    await expect(page.locator("#ask-athera-panel")).toBeVisible();
    await page.locator('[data-testid="ask-athera-button"]:visible').first().click();
    await expect(page.locator("#ask-athera-panel")).toHaveCount(0);

    await page.setViewportSize({ width: 390, height: 844 });
    await openPanel(page);
    await expect(page.locator("#ask-athera-panel")).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "s43-fullscreen-mobile-390.png"), fullPage: false });
    await page.keyboard.press("Escape");

    await page.setViewportSize({ width: 1440, height: 900 });
    await page.evaluate(() => {
      window.localStorage.setItem("athera.theme", "dark");
      document.documentElement.setAttribute("data-theme", "dark");
    });
    await openPanel(page);
    const composer = page.getByLabel(/Pertanyaan Anda|Your question/);
    await composer.fill("Which purchase orders are still open?");
    await composer.press("Enter");
    await expect(page.locator("#ask-athera-panel").locator("p", { hasText: /Fake model: found/ })).toBeVisible({ timeout: 20_000 });
    await page.screenshot({ path: path.join(evidenceDir, "s43-answer-dark-1440.png"), fullPage: false });

    await page.route("**/api/workspaces/*/entities/*/assistant/runs", async (route) => {
      await route.fulfill({
        status: 503,
        contentType: "application/json",
        body: JSON.stringify({ status: 503, errorCode: "service_unavailable", title: "Service unavailable", detail: "Try later." }),
      });
    });
    const retryComposer = page.getByLabel(/Pertanyaan Anda|Your question/);
    await retryComposer.fill("Which receipts are open?");
    await retryComposer.press("Enter");
    await expect(page.locator("#ask-athera-panel").getByRole("alert")).toContainText(/sedang tidak tersedia|not available/);
    await page.screenshot({ path: path.join(evidenceDir, "s43-error-unavailable-dark-1440.png"), fullPage: false });

    await page.evaluate(() => {
      window.localStorage.setItem("athera.theme", "light");
      document.documentElement.setAttribute("data-theme", "light");
    });
    await retryComposer.fill("Which items are on hold?");
    await retryComposer.press("Enter");
    await expect(page.locator("#ask-athera-panel").getByRole("alert").last()).toContainText(/sedang tidak tersedia|not available/);
    await page.screenshot({ path: path.join(evidenceDir, "s43-error-unavailable-light-1440.png"), fullPage: false });
  });

  test("prohibited journey hides SBY entry and same-origin run POST is forbidden", async ({ page }) => {
    await signInAs(page, "siti.rahayu@demo.athera.local");
    await page.goto(`/w/${tenantId}/${jktId}`);
    await expect(page.getByRole("button", { name: /Tanya Athera|Ask Athera/ })).toBeVisible();

    await page.goto(`/w/${tenantId}/${sbyId}`);
    await expect(page.getByRole("button", { name: /Tanya Athera|Ask Athera/ })).toHaveCount(0);

    const result = await page.evaluate(async ([tenant, entity]) => {
      const csrfResponse = await fetch("/api/auth/csrf", { credentials: "include" });
      const csrf = (await csrfResponse.json()) as { requestToken: string };
      const response = await fetch(`/api/workspaces/${tenant}/entities/${entity}/assistant/runs`, {
        method: "POST",
        credentials: "include",
        headers: { "content-type": "application/json", "X-CSRF-Token": csrf.requestToken },
        body: JSON.stringify({ threadId: null, message: "Which purchase orders are open?", locale: "id-ID", context: null }),
      });
      return { status: response.status, body: await response.json() };
    }, [tenantId, sbyId]);
    expect(result.status).toBe(403);
    expect(result.body.errorCode).toBe("insufficient_entity_permission");
  });
});

test("streams Markdown, saves feedback and switches between a stopped edit and the original", async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await signInAs(page, "rina.utami@demo.athera.local");
  await page.goto(`/w/${tenantId}/${jktId}/procurement`);
  await openPanel(page);
  const panel = page.locator("#ask-athera-panel");
  const composer = panel.getByLabel("Pertanyaan Anda");
  const screenshots = path.join(repoRoot, "docs/evidence/S43/chat-controls/screenshots");
  fs.mkdirSync(screenshots, { recursive: true });

  async function ask(question: string) {
    await composer.fill(question);
    await composer.press("Enter");
  }

  await ask("Which purchase orders are still open?");
  await expect(panel.getByRole("link", { name: /PO-\d{4}-\d+/ }).first()).toBeVisible();
  await panel.locator("summary").click();
  await expect(panel.getByText("Mencari catatan pembelian")).toBeVisible();
  await panel.getByRole("button", { name: "Jawaban membantu", exact: true }).click();
  await expect(panel.getByRole("button", { name: "Jawaban membantu", exact: true })).toHaveAttribute("aria-pressed", "true");
  await page.screenshot({ path: path.join(screenshots, "activity-feedback-desktop.png") });

  await ask("Compare the sample quantities");
  const stop = panel.getByRole("button", { name: "Hentikan jawaban" });
  await expect(panel.locator("p", { hasText: "Sample quantities by" })).toBeVisible();
  await expect(stop).toBeVisible();
  await expect(panel.getByRole("table")).toHaveCount(0);
  const table = panel.getByRole("table");
  await expect(table.getByRole("cell", { name: "12", exact: true })).toBeVisible();
  await expect(panel.locator("strong", { hasText: "Jakarta" })).toBeVisible();

  const questionArticle = panel.getByRole("article").filter({
    has: page.locator("p", { hasText: "Compare the sample quantities" }),
  });
  await questionArticle.hover();
  await questionArticle.getByRole("button", { name: "Ubah" }).click();
  await panel.getByRole("textbox", { name: "Ubah" }).fill("Show a slow answer");
  await panel.getByRole("button", { name: "Simpan", exact: true }).click();
  await expect(panel.locator("p", { hasText: "This is a response in" })).toBeVisible();
  await page.evaluate(() => document.documentElement.setAttribute("data-theme", "dark"));
  await page.screenshot({ path: path.join(screenshots, "streaming-stop-dark.png") });
  await page.evaluate(() => document.documentElement.setAttribute("data-theme", "light"));
  const cancellation = page.waitForResponse((response) => response.url().endsWith("/cancel") && response.status() === 204);
  await stop.click();
  await cancellation;
  await expect(panel.getByText("Jawaban dihentikan")).toBeVisible();
  await expect(panel.locator("p", { hasText: "This is a response in" })).toHaveCount(0);
  await expect(panel.locator("p", { hasText: "Compare the sample quantities" })).toHaveCount(0);

  await page.reload();
  await openPanel(page);
  await expect(panel.getByText("Jawaban dihentikan")).toHaveCount(1);
  const versions = panel.getByLabel("Versi percakapan");
  await versions.selectOption({ label: "Versi sebelumnya" });
  await expect(table.getByRole("cell", { name: "12", exact: true })).toBeVisible();
  await expect(panel.getByRole("button", { name: "Jawaban membantu", exact: true }).first()).toHaveAttribute("aria-pressed", "true");

  await page.setViewportSize({ width: 390, height: 844 });
  await table.scrollIntoViewIfNeeded();
  expect(await panel.evaluate((el) => el.scrollWidth <= el.clientWidth)).toBe(true);
  await page.screenshot({ path: path.join(screenshots, "formatted-original-mobile.png") });
  await versions.selectOption({ label: "Versi edit 1" });
  await expect(panel.getByText("Jawaban dihentikan")).toBeVisible();
});
