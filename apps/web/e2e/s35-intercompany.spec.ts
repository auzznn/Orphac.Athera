import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const tenant = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const entity = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101";
const counterpart = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa102";
const finance = `/w/${tenant}/${entity}/finance?tab=intercompany`;
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const evidence = path.resolve(__dirname, "../../../docs/evidence/S35");

async function signIn(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
  await page.goto(finance);
  await expect(page.getByRole("heading", { name: /Antar ?perusahaan|Intercompany/i, exact: true })).toBeVisible();
}

test("S35 prepares and posts a journal pair after independent step-up", async ({ page, browser }) => {
  test.setTimeout(90_000);
  const label = `S35 shared allocation ${Date.now()}`;
  await signIn(page, "siti.rahayu@demo.athera.local");
  await page.getByRole("button", { name: /Siapkan pasangan jurnal|Prepare journal pair/ }).click();
  await page.getByLabel(/Perusahaan lawan transaksi|Counterparty company/).selectOption(counterpart);
  await page.getByLabel(/Posisi perusahaan aktif|Active company position/).selectOption("receivable");
  await page.getByLabel(/Akun lawan perusahaan aktif|Active-company offset account/).selectOption({ label: "4100 · Pendapatan Penjualan" });
  await page.getByLabel(/Akun lawan perusahaan pasangan|Counterparty offset account/).selectOption({ label: "5300 · Beban Operasional Umum" });
  await page.getByLabel(/Jumlah|Amount/, { exact: true }).fill("125000.2301");
  await page.getByLabel(/Tanggal pembukuan|Posting date/).fill("2026-11-17");
  await page.getByLabel(/Alasan tercatat|Recorded reason/).fill(label);
  await page.getByRole("button", { name: /^Simpan$|^Save$/ }).click();
  const row = page.getByRole("listitem").filter({ hasText: label });
  await expect(row).toContainText(/Menunggu persetujuan|Awaiting approval/);
  await expect(row.getByRole("button", { name: /^Tinjau$|^Review$/ })).toHaveCount(0);

  const reviewer = await browser.newPage({ viewport: { width: 1280, height: 900 } });
  try {
    await signIn(reviewer, "budi.santoso@demo.athera.local");
    const candidate = reviewer.getByRole("listitem").filter({ hasText: label });
    await candidate.getByRole("button", { name: /^Tinjau$|^Review$/ }).click();
    const post = reviewer.getByRole("button", { name: /Setujui dan bukukan|Approve and post both journals/ });
    await expect(reviewer.getByRole("heading", { name: /Tinjau pembukuan kedua perusahaan|Review both sides before posting/ })).toBeVisible();
    await post.click();
    const verify = reviewer.getByRole("dialog");
    await expect(verify).toContainText(/Verifikasi ulang diperlukan|Re-authentication required/);
    await verify.locator("#step-up-password").fill(password);
    await verify.getByRole("button", { name: /^Verifikasi$|^Verify$/ }).click();
    await expect(verify).toContainText(/Verifikasi berhasil|Verification succeeded|fresh verification/i);
    await verify.getByRole("button", { name: /^Tutup$|^Close$/ }).click();
    await post.click();
    await expect(candidate).toContainText(/Dibukukan|Posted/);
    await expect(candidate.getByText(/[\da-f]{8}-[\da-f-]{27} · [\da-f]{8}-[\da-f-]{27}/i)).toBeVisible();
    await reviewer.screenshot({ path: path.join(evidence, "journal-pair-desktop.png"), fullPage: true });
    await reviewer.setViewportSize({ width: 390, height: 844 });
    await expect(candidate).toBeVisible();
    expect(await reviewer.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
    await reviewer.screenshot({ path: path.join(evidence, "journal-pair-mobile.png"), fullPage: true });
  } finally {
    await reviewer.close();
  }
});
