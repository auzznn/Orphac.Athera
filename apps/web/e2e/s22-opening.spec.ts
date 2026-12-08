import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S22/screenshots");

const TENANT_NUSA_ID = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01";
const ENTITY_CUTOVER = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaa122";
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

test("S22 opening cash, independent approval, tax evidence and go-live", async ({ page, browser }) => {
  test.setTimeout(180_000);
  fs.mkdirSync(evidenceDir, { recursive: true });
  const url = `/w/${TENANT_NUSA_ID}/${ENTITY_CUTOVER}/finance`;
  async function open(p: Page) {
    await p.goto(url);
    await p.getByRole("tab", { name: /Saldo awal|Opening balances/i }).click();
    await expect(p.getByRole("heading", { name: /CUTOVER/ })).toBeVisible();
  }
  async function confirm(p: Page, name: RegExp, stepUp = false) {
    async function click() {
      await p.getByRole("button", { name, exact: true }).first().click();
      await p.getByRole("dialog").getByRole("button", { name }).click();
    }
    await click();
    if (stepUp) { await completeStepUp(p); await click(); }
  }
  await signInAs(page, "budi.santoso@demo.athera.local");
  await open(page);
  await page.getByLabel(/^Dokumen$|^Run$/).selectOption({ index: 1 });
  await page.getByLabel(/^Debit \(Rp\)$/).fill("1200000.50");
  await page.getByRole("button", { name: /Simpan baris|Save lines/ }).click();
  await page.getByRole("button", { name: /^Ajukan$|^Submit$/ }).click();
  await expect(page.getByLabel(/^Dokumen$|^Run$/).locator("option:checked")).toContainText("SUBMITTED");
  const other = await browser.newContext();
  try {
    const reviewer = await other.newPage();
    await signInAs(reviewer, "siti.rahayu@demo.athera.local");
    await open(reviewer);
    await reviewer.getByLabel(/^Dokumen$|^Run$/).selectOption({ index: 1 });
    await confirm(reviewer, /^Setujui dan posting$|^Approve and post$/, true);
    await expect(reviewer.getByLabel(/^Dokumen$|^Run$/).locator("option:checked")).toContainText("POSTED");
    await open(page);
    const attest = /^Atestasi$|^Attest$/;
    const count = await page.getByRole("button", { name: attest }).count();
    expect(count).toBeGreaterThan(0);
    for (let i = 0; i < count; i++) {
      await page.getByLabel(/Referensi tinjauan pajak|Tax review evidence/).fill("Synthetic review S22 UAT");
      await confirm(page, attest, i === 0);
      await expect(page.getByRole("button", { name: attest })).toHaveCount(count - i - 1);
    }
    await page.getByLabel(/Bukti tinjauan kebijakan pencocokan|Match policy review evidence/).fill("UAT exact match");
    await confirm(page, /^Setujui pencocokan tepat$|^Review exact match$/);
    await expect(page.getByLabel(/Bukti tinjauan kebijakan pencocokan|Match policy review evidence/)).toHaveCount(0);
    await open(reviewer);
    const activate = /^Aktifkan operasi$|^Go live$/;
    await expect(reviewer.getByRole("button", { name: activate })).toBeEnabled();
    await reviewer.screenshot({ path: path.join(evidenceDir, "opening-ready.png"), fullPage: true });
    await reviewer.setViewportSize({ width: 390, height: 844 });
    await reviewer.screenshot({ path: path.join(evidenceDir, "opening-mobile.png"), fullPage: true });
    await confirm(reviewer, activate);
    await expect(reviewer.getByRole("heading", { name: /LIVE/ })).toBeVisible();
  } finally { await other.close(); }
});
