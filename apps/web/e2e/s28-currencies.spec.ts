import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { signOut } from "./account-actions";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S28/screenshots");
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

test.describe("S28 Currencies and Exchange Rates", () => {
  test.beforeAll(() => {
    fs.mkdirSync(evidenceDir, { recursive: true });
  });

  test("S28-E2E-01 controller adds USD currency, officer submits BI rate, controller independently approves rate", async ({ page }) => {
    test.setTimeout(90_000);

    // 1. Group Controller (finance.config.manage) adds USD currency.
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await page.locator("#tab-btn-coa").click();

    const section = page.locator("#finance-currencies");
    await expect(section).toBeVisible();
    await section.locator("#ccy-code").fill("USD");
    await section.locator("#ccy-name").fill("US Dollar");
    await section.locator("#ccy-symbol").fill("$");
    await section.getByRole("button", { name: /Simpan mata uang|Save currency/ }).click();
    await expect(section).toContainText("US Dollar");

    // 2. Finance Officer (Siti) submits draft BI middle rate.
    await signOut(page);
    await signInAs(page, "siti.rahayu@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await page.locator("#tab-btn-coa").click();

    await section.locator("#fx-from").fill("USD");
    await section.locator("#fx-type").selectOption("ACCOUNTING");
    await section.locator("#fx-date").fill("2026-11-01");
    await section.locator("#fx-rate").fill("16000");
    await section.locator("#fx-ref").fill("BI-E2E-2026-11-01");
    await section.getByRole("button", { name: /Ajukan kurs|Submit rate/ }).click();
    await expect(section).toContainText("BI-E2E-2026-11-01");
    await expect(section).toContainText("DRAFT");

    // 3. Group Controller (Budi) independently approves Siti's draft rate.
    await signOut(page);
    await signInAs(page, "budi.santoso@demo.athera.local");
    await page.goto(`/w/${TENANT_NUSA_ID}/${ENTITY_NUSA_JKT_ID}/finance`);
    await page.locator("#tab-btn-coa").click();

    await expect(section).toContainText("BI-E2E-2026-11-01");
    await section.getByRole("button", { name: /Setujui|Approve/ }).first().click();
    await expect(section).toContainText("APPROVED");
    await section.screenshot({ path: path.join(evidenceDir, "s28-currencies.png") });
  });
});
