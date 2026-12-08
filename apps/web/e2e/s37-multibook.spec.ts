import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const finance = "/w/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa101/finance";
const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
const evidence = path.resolve(__dirname, "../../../docs/evidence/S37");
const selectBook = (page: Page) => page.getByRole("combobox", { name: /Accounting book|Buku akuntansi/ });
const journalWorkspace = (page: Page) => page.getByRole("button", { name: /Open journal workspace|Buka ruang kerja jurnal/ });

async function signIn(page: Page, email: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).toHaveURL(/\/$/);
  await page.goto(`${finance}?tab=books`);
  await expect(page.getByRole("heading", { name: /Accounting books|Buku akuntansi/ })).toBeVisible();
}

async function verifyPassword(page: Page) {
  const dialog = page.getByRole("dialog");
  await dialog.locator("#step-up-password").fill(password);
  await dialog.getByRole("button", { name: /^Verifikasi$|^Verify$/ }).click();
  await expect(dialog).toContainText(/Verifikasi berhasil|Verification succeeded|fresh verification/i);
  await dialog.getByRole("button", { name: /^Tutup$|^Close$/ }).click();
}

test("S37 closes and reopens a fiscal book and approves a correction in its own register", async ({ page, browser }) => {
  test.setTimeout(90_000);
  const suffix = String(Date.now()).slice(-7);
  const code = `FISCAL-${suffix}`;
  const name = "Yearly fiscal corrections";
  const label = `${code} · ${name}`;
  const reference = `S37-${suffix}`;
  await signIn(page, "budi.santoso@demo.athera.local");
  await page.getByRole("textbox", { name: /Book code|Kode buku/ }).fill(code);
  await page.getByRole("textbox", { name: /Book name|Nama buku/ }).fill(name);
  await page.getByRole("button", { name: /Create adjustment book|Buat buku penyesuaian/ }).click();
  await expect(selectBook(page).locator("option:checked")).toHaveText(label);
  const period = page.getByRole("combobox", { name: /Book period|Periode buku/ });
  const closedMonth = period.getByRole("option", { name: /2026-10/ });
  await expect(closedMonth).toHaveCount(1);
  await period.selectOption((await closedMonth.getAttribute("value"))!);
  const reason = page.getByRole("textbox", { name: /Reason|Alasan/ });
  const close = page.getByRole("button", { name: /Close book period|Tutup periode buku/ });
  await reason.fill("Fiscal review complete");
  await close.click();
  await verifyPassword(page);
  await close.click();
  await expect(period.locator("option:checked")).toHaveText(/2026-10 · (Closed|Ditutup)/);
  await page.screenshot({ path: path.join(evidence, "closed-period-desktop.png"), fullPage: true });
  await reason.fill("Record fiscal correction");
  await page.getByRole("button", { name: /Reopen book period|Buka kembali periode buku/ }).click();
  await expect(period.locator("option:checked")).toHaveText(/2026-10 · (Open|Terbuka)/);
  await journalWorkspace(page).click();

  const maker = await browser.newPage({ viewport: { width: 390, height: 844 } });
  try {
    await signIn(maker, "siti.rahayu@demo.athera.local");
    await selectBook(maker).selectOption({ label });
    await journalWorkspace(maker).click();
    await maker.locator("#journal-date").fill("2026-10-15");
    await maker.locator("#journal-source-key").fill(reference);
    await maker.locator("#journal-memo").fill("Fiscal adjustment supported by close workpapers");
    await maker.locator("#draft-acc-0").selectOption({ label: "5300 — Beban Operasional Umum" });
    await maker.locator("#draft-acc-1").selectOption({ label: "3100 — Modal Disetor" });
    await maker.locator("#draft-debit-0").fill("1.0001");
    await maker.locator("#draft-credit-1").fill("1.0001");
    await maker.getByRole("button", { name: /Ajukan jurnal|Submit journal for approval/ }).click();
    await expect(maker.getByText(/Rincian permintaan jurnal|Journal request detail/)).toBeVisible();
    expect(await maker.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(390);
    await maker.screenshot({ path: path.join(evidence, "adjustment-mobile.png"), fullPage: true });
  } finally {
    await maker.close();
  }

  await page.reload();
  await selectBook(page).selectOption({ label });
  await journalWorkspace(page).click();
  await page.getByRole("button", { name: reference, exact: true }).click();
  await page.getByRole("button", { name: /^Setujui$|^Approve$/ }).click();
  await expect(page.getByRole("button", { name: /Jurnal terposting|Posted journal/ })).toBeVisible();
  await page.getByRole("button", { name: /Ganti buku|Switch book/ }).click();
  await expect(selectBook(page).locator("option:checked")).toHaveText(/Commercial|Komersial/);
  await journalWorkspace(page).click();
  await expect(page.getByText(reference, { exact: true })).toHaveCount(0);
});
