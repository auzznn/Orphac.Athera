import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S21/screenshots");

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

test.describe("S21 Close management: soft locks, checklist, four-eyes reopen", () => {
  test.beforeAll(() => {
    fs.mkdirSync(evidenceDir, { recursive: true });
  });

  test("S21-E2E-01 soft-lock toggles persist and permanent lock is only offered for closed periods", async ({ page }) => {
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await page.getByRole("tab", { name: /Periode fiskal & pajak|Periods & tax rules/ }).click();

    const novRow = page.getByRole("row", { name: /^2026-11\b/ });
    await expect(novRow).toBeVisible();

    // OPEN period: soft locks available, permanent lock is not offered.
    const lockAr = novRow.getByLabel(/Kunci A\/R|Lock A\/R/);
    const lockAp = novRow.getByLabel(/Kunci A\/P|Lock A\/P/);
    const lockAll = novRow.getByLabel(/Kunci semua|Lock all/);
    await expect(lockAr).toBeVisible();
    await expect(lockAr).not.toBeChecked();
    await expect(novRow.getByRole("button", { name: /^Tutup periode$|^Close period$/ })).toBeVisible();
    await expect(novRow.getByRole("button", { name: /Kunci permanen|Lock permanently/ })).toHaveCount(0);

    await lockAr.click();
    await expect(lockAr).toBeChecked();
    await lockAll.click();
    await expect(lockAll).toBeChecked();
    await page.screenshot({ path: path.join(evidenceDir, "s21-soft-locks-set-desktop.png"), fullPage: true });

    // Persisted server-side: a reload keeps the locks.
    await page.reload();
    await page.getByRole("tab", { name: /Periode fiskal & pajak|Periods & tax rules/ }).click();
    const novRowAfter = page.getByRole("row", { name: /^2026-11\b/ });
    await expect(novRowAfter.getByLabel(/Kunci A\/R|Lock A\/R/)).toBeChecked();
    await expect(novRowAfter.getByLabel(/Kunci semua|Lock all/)).toBeChecked();

    // Restore the demo state.
    await novRowAfter.getByLabel(/Kunci A\/R|Lock A\/R/).click();
    await expect(novRowAfter.getByLabel(/Kunci A\/R|Lock A\/R/)).not.toBeChecked();
    await novRowAfter.getByLabel(/Kunci semua|Lock all/).click();
    await expect(novRowAfter.getByLabel(/Kunci semua|Lock all/)).not.toBeChecked();
    await expect(novRowAfter.getByLabel(/Kunci A\/P|Lock A\/P/)).not.toBeChecked();
    await page.screenshot({ path: path.join(evidenceDir, "s21-soft-locks-restored-desktop.png"), fullPage: true });

    // Any CLOSED period row: permanent lock offered, soft locks are not.
    // (Which periods are closed depends on earlier specs sharing this database.)
    const lockButtons = page.getByRole("button", { name: /Kunci permanen|Lock permanently/ });
    if ((await lockButtons.count()) > 0) {
      const closedRow = page.getByRole("row").filter({ has: lockButtons.first() });
      await expect(closedRow.getByLabel(/Kunci A\/R|Lock A\/R/)).toHaveCount(0);
    }
  });

  test("S21-E2E-02 close drawer shows the ordered checklist and reopen requests are visible to the controller", async ({ page }) => {
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/reports`);
    await expect(page.getByLabel(/Ringkasan KPI akuntansi|Accounting KPI summary/i)).toBeVisible({ timeout: 15_000 });
    await page.getByRole("tab", { name: /Rekonsiliasi & tutup periode|Reconciliation & close/i }).click();

    await expect(page.getByText(/Permintaan buka kembali|Reopen requests/)).toBeVisible();

    const novRow = page.locator("tbody tr", { hasText: "2026-11" }).first();
    const closeBtn = novRow.getByRole("button", { name: /Tutup periode|Close period/i });
    test.skip((await closeBtn.count()) === 0, "2026-11 already closed by an earlier spec");
    await closeBtn.click();
    await expect(page.getByText(/Daftar periksa penutupan \(berurutan\)|Close checklist \(in order\)/i)).toBeVisible({ timeout: 15_000 });

    // Ordered items render in order with explicit status text.
    const items = page.locator("[data-checklist-item]");
    await expect(items).toHaveCount(8);
    await expect(items.nth(0)).toContainText(/Periode sebelumnya sudah ditutup|Earlier periods closed/);
    await expect(items.nth(3)).toContainText(/Pengakuan pendapatan dan beban dibukukan|Revenue and expense recognition posted/);
    await expect(items.nth(4)).toContainText(/Revaluasi kurs akhir periode|Period-end FX revaluation/);
    await expect(items.nth(7)).toContainText(/Akun kontrol cocok|Control accounts match/);
    await page.screenshot({ path: path.join(evidenceDir, "s21-close-checklist-desktop.png"), fullPage: true });

    await page.setViewportSize({ width: 390, height: 844 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth)).toBe(false);
    await page.screenshot({ path: path.join(evidenceDir, "s21-close-checklist-mobile.png"), fullPage: true });

    // Do not close: cancel the drawer so the shared demo period stays open.
    await page.setViewportSize({ width: 1280, height: 800 });
    await page.getByRole("button", { name: /^Batal$|^Cancel$/ }).last().click();
  });
});
