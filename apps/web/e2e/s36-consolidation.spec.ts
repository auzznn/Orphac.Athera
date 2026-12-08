import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { financialPeriodRow } from "./financial-period";

const tenant = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const entity = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const finance = `/w/${tenant}/${entity}/finance?tab=consolidation`;
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const evidence = path.resolve(__dirname, "../../../docs/evidence/S36");

async function signIn(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
  await page.goto(finance);
  await expect(page.getByRole("heading", { name: /Group consolidation|Konsolidasi grup/ })).toBeVisible();
  await page.getByLabel(/Consolidation month|Bulan konsolidasi/).fill("2026-10");
}

test("S36 previews, prepares and independently publishes reconciled group statements", async ({ page, browser }) => {
  test.setTimeout(90_000);
  await signIn(page, "budi.santoso@demo.athera.local");
  await page.getByRole("tab", { name: /Periode fiskal & pajak|Periods & tax rules/ }).click();
  const october = financialPeriodRow(page, "2026-10");
  await expect(october).toBeVisible();
  const close = october.getByRole("button", { name: /^Tutup periode$|^Close period$/ });
  if (await close.isVisible()) await close.click();
  await expect(october).toContainText(/Ditutup|Closed|Terkunci|Locked/);
  await page.getByRole("tab", { name: /^Konsolidasi$|^Consolidation$/ }).click();
  await page.getByLabel(/Consolidation month|Bulan konsolidasi/).fill("2026-10");
  await page.getByRole("button", { name: /Preview consolidation|Pratinjau konsolidasi/ }).click();
  await expect(page.getByRole("heading", { name: /Consolidated statements|Laporan konsolidasian/ })).toBeVisible();
  await page.getByRole("button", { name: /Prepare package|Siapkan paket/ }).click();
  const id = page.getByText(/^(Run ID|ID proses):/);
  await expect(id).toBeVisible();
  const run = (await id.textContent())!.split(": ")[1];

  const reviewer = await browser.newPage({ viewport: { width: 1280, height: 900 } });
  try {
    await signIn(reviewer, "siti.rahayu@demo.athera.local");
    await reviewer.getByLabel(/Run ID to review|ID proses untuk ditinjau/).fill(run);
    await reviewer.getByRole("button", { name: /Review package|Tinjau paket/ }).click();
    const publish = reviewer.getByRole("button", { name: /Publish group close|Terbitkan tutup buku grup/ });
    await publish.click();
    const verify = reviewer.getByRole("dialog");
    await verify.locator("#step-up-password").fill(password);
    await verify.getByRole("button", { name: /^Verifikasi$|^Verify$/ }).click();
    await expect(verify).toContainText(/Verifikasi berhasil|Verification succeeded|fresh verification/i);
    await verify.getByRole("button", { name: /^Tutup$|^Close$/ }).click();
    await publish.click();
    await expect(reviewer.getByText(/Published · Reconciled|Diterbitkan · Direkonsiliasi/)).toBeVisible();
    await reviewer.screenshot({ path: path.join(evidence, "published-desktop.png"), fullPage: true });
    await reviewer.setViewportSize({ width: 390, height: 844 });
    expect(await reviewer.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
    await reviewer.screenshot({ path: path.join(evidence, "published-mobile.png"), fullPage: true });
  } finally {
    await reviewer.close();
  }
});
