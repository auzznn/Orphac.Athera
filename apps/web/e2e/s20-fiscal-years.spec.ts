import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { financialPeriodRow } from "./financial-period";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S20/screenshots");

const TENANT_NUSA_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const ENTITY_NUSA_JKT_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const demoPassword = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";

async function signInAs(page: Page, email: string) {
  await page.setViewportSize({ width: 1280, height: 800 });
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(demoPassword);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
}

async function completeStepUp(page: Page) {
  await expect(page.getByRole("dialog")).toContainText(/Verifikasi ulang diperlukan|Re-authentication required/);
  await page.locator("#step-up-password").fill(demoPassword);
  await page.getByRole("button", { name: /^Verifikasi$|^Verify$/ }).click();
  await expect(page.getByRole("dialog")).toContainText(/Verifikasi berhasil|Verification succeeded|fresh verification/i);
  await page.getByRole("dialog").getByRole("button", { name: /^Tutup$|^Close$/ }).click();
}

test.describe("S20 Fiscal years, period balances and statements", () => {
  test.beforeAll(() => {
    fs.mkdirSync(evidenceDir, { recursive: true });
  });

  test("S20-E2E-01 create, close and reopen a fiscal year with blockers shown as text", async ({ page }) => {
    test.setTimeout(150_000);
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await page.getByRole("tab", { name: /Periode fiskal & pajak|Periods & tax rules/ }).click();

    const panel = page.locator("#fiscal-years");
    await expect(panel).toContainText(/Tahun buku|Fiscal years/);
    await panel.getByRole("button", { name: /Aksi 2026|Action 2026/ }).click();
    const detail = page.locator("#fiscal-year-detail");
    await expect(detail).toContainText(/Ada periode 1–13 yang belum dibuat|Some of periods 1–13 are not created/);
    await expect(detail).toContainText(/Periode 1–12 belum semuanya ditutup|Not all of periods 1–12 are closed/);
    await expect(detail.getByRole("button", { name: /Tutup tahun buku|Close fiscal year/ })).toBeDisabled();
    await panel.screenshot({ path: path.join(evidenceDir, "s20-fiscal-year-blockers-desktop.png") });

    await page.locator("#new-fiscal-year").fill("2025");
    await page.getByRole("button", { name: /Buat 13 periode|Create 13 periods/ }).click();
    await expect(panel.getByRole("row", { name: /^2025/ })).toContainText("0 / 12");
    await expect(page.getByRole("row", { name: /2025-13/ })).toContainText(/Penyesuaian|Adjustment/);

    for (let n = 1; n <= 12; n++) {
      const row = page.getByRole("row", { name: new RegExp(`^2025-${String(n).padStart(2, "0")}\\b`) });
      await row.getByRole("button", { name: /^Tutup periode$|^Close period$/ }).click();
      await expect(row).toContainText(/Ditutup|Closed/);
    }

    await panel.getByRole("button", { name: /Aksi 2025|Action 2025/ }).click();
    await expect(detail).toContainText(/Siap ditutup|Ready to close/);
    await page.locator("#fiscal-year-note").fill("Tutup buku 2025 (E2E)");
    await page.screenshot({ path: path.join(evidenceDir, "s20-fiscal-year-ready-desktop.png"), fullPage: true });

    const closeButton = detail.getByRole("button", { name: /Tutup tahun buku|Close fiscal year/ });
    await closeButton.click();
    await completeStepUp(page);
    await closeButton.click();
    await expect(panel.getByRole("row", { name: /^2025/ })).toContainText(/Ditutup|Closed/, { timeout: 20_000 });
    await expect(detail).toContainText(/Ditutup oleh Budi Santoso|Closed by Budi Santoso/);
    await page.screenshot({ path: path.join(evidenceDir, "s20-fiscal-year-closed-desktop.png"), fullPage: true });

    // S21: a fiscal-year reopen is a four-eyes request. Budi requests, Siti approves on the reports page.
    await detail.getByRole("button", { name: /Ajukan buka kembali tahun|Request year reopen/ }).click();
    await expect(page.getByText(/Tuliskan alasan membuka kembali tahun buku|Write the reason for reopening/)).toBeVisible();
    await page.locator("#fiscal-year-reopen-reason").fill("Koreksi auditor (E2E)");
    await detail.getByRole("button", { name: /Ajukan buka kembali tahun|Request year reopen/ }).click();
    await expect(page.getByText(/menunggu persetujuan di halaman Laporan|waits for approval on the Reports page/)).toBeVisible({ timeout: 20_000 });

    const sitiContext = await page.context().browser()!.newContext();
    const sitiPage = await sitiContext.newPage();
    try {
      await signInAs(sitiPage, "siti.rahayu@demo.athera.local");
      await sitiPage.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/reports`);
      await expect(sitiPage.getByLabel(/Ringkasan KPI akuntansi|Accounting KPI summary/i)).toBeVisible({ timeout: 15_000 });
      const request = sitiPage.locator('[data-reopen-request="2025-13"]').first();
      await expect(request).toBeVisible({ timeout: 15_000 });
      await expect(request).toContainText(/Tahun buku|Fiscal year/);
      await request.getByLabel(/Catatan keputusan|Decision note/).fill("Disetujui, koreksi auditor");
      const approveBtn = request.getByRole("button", { name: /Setujui & buka kembali|Approve & reopen/ });
      await approveBtn.click();
      await completeStepUp(sitiPage);
      await approveBtn.click();
      await expect(request).toContainText(/Disetujui|Approved/, { timeout: 20_000 });
    } finally {
      await sitiContext.close();
    }

    await page.reload();
    await page.getByRole("tab", { name: /Periode fiskal & pajak|Periods & tax rules/ }).click();
    await panel.getByRole("button", { name: /Aksi 2025|Action 2025/ }).click();
    await expect(detail).toContainText(/Dibuka kembali|Reopened/, { timeout: 20_000 });
    await expect(panel.getByRole("row", { name: /^2025/ })).toContainText(/Terbuka|Open/);

    await page.setViewportSize({ width: 390, height: 844 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth)).toBe(false);
    await panel.screenshot({ path: path.join(evidenceDir, "s20-fiscal-years-mobile.png") });

    await page.locator("#fiscal-year-note").fill("Restore closed fiscal year after reopen verification");
    await detail.getByRole("button", { name: /Tutup tahun buku|Close fiscal year/ }).click();
    await expect(panel.getByRole("row", { name: /^2025/ })).toContainText(/Ditutup|Closed/);
    const october = financialPeriodRow(page, "2026-10");
    await october.getByRole("button", { name: /^Tutup periode$|^Close period$/ }).click({ timeout: 10_000 });
    await expect(october).toContainText(/Ditutup|Closed/);
  });

  test("S20-E2E-02 reports run a year-to-date range with balance-sheet earnings and a reconciled cash flow", async ({ page }) => {
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/reports`);
    await expect(page.getByLabel(/Ringkasan KPI akuntansi|Accounting KPI summary/i)).toBeVisible({ timeout: 15_000 });

    const toSelect = page.getByLabel(/^Sampai periode$|^To period$/);
    const novValue = await toSelect.locator("option", { hasText: "2026-11" }).first().getAttribute("value");
    await toSelect.selectOption(novValue!);
    await page.getByRole("button", { name: /Tahun berjalan \(YTD\)|Year to date/ }).click();
    await page.getByRole("tab", { name: /Laba Rugi|P&L/i }).click();
    await expect(page.locator("#reports-panel-statements")).toContainText("2026-10..2026-11");
    await expect(page.locator("#reports-panel-statements")).toContainText(/Laba \/ \(rugi\) tahun berjalan|Current year earnings/i);
    await expect(page.locator("#reports-cash-flow")).toContainText(/Arus kas cocok dengan perubahan saldo kas|Cash flow agrees/);
    await page.screenshot({ path: path.join(evidenceDir, "s20-reports-range-statements-desktop.png"), fullPage: true });
    await page.locator("#reports-cash-flow").screenshot({ path: path.join(evidenceDir, "s20-cash-flow-desktop.png") });
  });
});
