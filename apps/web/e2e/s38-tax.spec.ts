import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const finance = "/w/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101/finance";
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const panel = (page: Page) => page.getByRole("region", { name: /Tax periods|Periode pajak/ });

async function signIn(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
  await page.goto(finance);
  await page.getByRole("tab", { name: /Fiscal Periods & Tax|Periode fiskal & pajak/i }).click();
}

test("S38 independently publishes, locks and reopens a tax period", async ({ page, browser }) => {
  const code = "E2E-TAX";
  await signIn(page, "budi.santoso@demo.athera.local");
  await panel(page).getByLabel(/Period code|Kode periode/).fill(code);
  await panel(page).getByLabel(/Start date|Tanggal mulai/).fill("2099-01-01");
  await panel(page).getByLabel(/End date|Tanggal akhir/).fill("2099-01-31");
  await panel(page).getByLabel(/Request reason|Alasan permintaan/).fill("Independent tax calendar");
  await panel(page).getByRole("button", { name: /Propose period|Usulkan periode/ }).click();
  const row = (view: Page) => panel(view).getByRole("listitem").filter({ hasText: code });
  await expect(row(page)).toContainText(/Draft|Draf/);
  await expect(row(page).getByRole("button", { name: /Review period|Tinjau periode/ })).toHaveCount(0);

  const checker = await browser.newPage({ viewport: { width: 390, height: 844 } });
  try {
    await signIn(checker, "siti.rahayu@demo.athera.local");
    const decision = panel(checker).getByRole("button", { name: /Approve period action|Setujui tindakan periode/ });
    async function approve(expected: RegExp, stepUp = false) {
      await checker.reload();
      await checker.getByRole("tab", { name: /Fiscal Periods & Tax|Periode fiskal & pajak/i }).click();
      await row(checker).getByRole("button", { name: /Review period|Tinjau periode/ }).click();
      await panel(checker).getByLabel(/Action reason|Alasan tindakan/).fill("Reviewed against calendar");
      await decision.click();
      if (stepUp) {
        const dialog = checker.getByRole("dialog");
        await dialog.locator("#step-up-password").fill(password);
        await dialog.getByRole("button", { name: /^Verifikasi$|^Verify$/ }).click();
        await expect(dialog).toContainText(/Verifikasi berhasil|Verification succeeded|fresh verification/i);
        await dialog.getByRole("button", { name: /^Tutup$|^Close$/ }).click();
        await decision.click();
      }
      await expect(row(checker)).toContainText(expected);
      await expect(decision).toHaveCount(0);
    }
    async function request(button: RegExp) {
      await page.reload();
      await page.getByRole("tab", { name: /Fiscal Periods & Tax|Periode fiskal & pajak/i }).click();
      await row(page).getByRole("button", { name: button }).click();
      await panel(page).getByLabel(/Action reason|Alasan tindakan/).fill("Tax period control");
      await panel(page).getByRole("button", { name: /Send request|Kirim permintaan/ }).click();
      await expect(row(page)).toContainText(/Requested|Diusulkan/);
    }
    await approve(/E2E-TAX · (Open|Terbuka)/, true);
    await request(/Request lock|Minta kunci/);
    await approve(/E2E-TAX · (Locked|Terkunci)/);
    expect(await panel(checker).evaluate((el) => el.scrollWidth)).toBeLessThanOrEqual(390);
    await request(/Request reopen|Minta buka kembali/);
    await approve(/E2E-TAX · (Open|Terbuka)/);
  } finally {
    await checker.close();
  }
});

test("S38 filters and downloads all matching tax register rows", async ({ page }) => {
  await signIn(page, "budi.santoso@demo.athera.local");
  const report = page.getByRole("region", { name: /Tax registers|Register pajak/ });
  await report.getByRole("combobox", { name: "Register", exact: true }).selectOption("PPN_OUTPUT");
  await report.getByLabel(/From tax date|Dari tanggal pajak/).fill("2026-01-01");
  await report.getByLabel(/Through tax date|Sampai tanggal pajak/).fill("2026-12-31");
  await report.getByRole("button", { name: /Run report|Jalankan laporan/ }).click();
  await expect(report.getByRole("heading", { name: /PPN output|PPN keluaran/ })).toBeVisible();
  const downloadEvent = page.waitForEvent("download");
  await report.getByRole("link", { name: /Export all CSV|Ekspor semua CSV/ }).click();
  const download = await downloadEvent;
  expect(download.suggestedFilename()).toBe("tax-ppn_output.csv");
  expect(await download.failure()).toBeNull();
});
