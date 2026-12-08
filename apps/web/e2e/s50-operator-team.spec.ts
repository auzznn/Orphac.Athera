import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { expect, test, type Page } from "@playwright/test";
import { computeTotp, ensureOperatorPassword, saveOperatorTotpKey, signInOperatorAccount } from "./operator-account";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S50");

async function enrolMfaIfRequired(page: Page, password: string): Promise<void> {
  const mfaRequired = page.getByText(/Autentikasi multi-faktor wajib|Multi-factor authentication required/);
  if (!(await mfaRequired.isVisible().catch(() => false))) return;
  await page.goto("/profile");
  await page.getByRole("tab", { name: /Autentikasi|Authentication/ }).click();
  const setupResponse = page.waitForResponse((response) =>
    response.url().includes("/api/auth/mfa/setup") && response.request().method() === "POST");
  await page.getByRole("button", { name: /Daftarkan authenticator|Enroll authenticator/ }).click();
  let setup = await setupResponse;
  if (setup.status() === 403) {
    await page.getByLabel(/Kata sandi akun|Account password/).fill(password);
    await page.getByRole("button", { name: /^(Verifikasi|Verify)$/ }).click();
    await page.getByRole("button", { name: /^(Tutup|Close)$/ }).click();
    const retryResponse = page.waitForResponse((response) =>
      response.url().includes("/api/auth/mfa/setup") && response.request().method() === "POST");
    await page.getByRole("button", { name: /Daftarkan authenticator|Enroll authenticator/ }).click();
    setup = await retryResponse;
  }
  expect(setup.status()).toBe(200);
  const body = await setup.json() as { sharedKey: string };
  saveOperatorTotpKey(body.sharedKey);
  await page.locator("#totp-verify").fill(computeTotp(body.sharedKey));
  await page.getByRole("button", { name: /Verifikasi & aktifkan|Verify & enable/ }).click();
  await expect(page.getByText(/Authenticator diaktifkan|Authenticator enabled/)).toBeVisible();
}

async function completeStepUpIfAsked(page: Page, password: string): Promise<boolean> {
  const dialog = page.getByRole("dialog").filter({ hasText: /Verifikasi ulang|re-verification|Re-verification/i });
  try {
    await dialog.waitFor({ state: "visible", timeout: 6_000 });
  } catch {
    return false;
  }
  const passwordField = dialog.locator("input[type='password']");
  if (await passwordField.count() === 0) return false;
  await passwordField.first().fill(password);
  await dialog.getByRole("button", { name: /^(Verifikasi|Verify)$/ }).click();
  const closeButton = dialog.getByRole("button", { name: /^(Tutup|Close)$/ });
  await closeButton.waitFor({ state: "visible", timeout: 10_000 });
  await closeButton.click();
  await dialog.waitFor({ state: "hidden", timeout: 5_000 }).catch(() => {});
  return true;
}

test.use({ trace: "off", screenshot: "off" });
test.skip(process.env.ATHERA_OPERATOR_CONSOLE_E2E !== "1", "Requires the opted-in fresh operator sandbox");

test.describe("S50 operator team management", () => {
  test("super admin manages the team roster end to end", async ({ browser, baseURL }) => {
    test.setTimeout(240_000);
    fs.mkdirSync(evidenceDir, { recursive: true });
    expect(new URL(baseURL ?? "http://127.0.0.1:3200").hostname).toBe("127.0.0.1");

    const context = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const page = await context.newPage();
    const password = await ensureOperatorPassword(page);
    await signInOperatorAccount(page, password);
    await enrolMfaIfRequired(page, password);

    // Open the team page from the nav.
    await page.goto("/operator");
    await page.getByRole("link", { name: /^(Tim|Team)$/ }).first().click();
    await expect(page).toHaveURL(/\/operator\/team/);
    await expect(page.getByRole("heading", { name: /^(Tim|Team)$/ })).toBeVisible();
    // Wait until the roster rows have rendered before the evidence screenshot.
    await page.waitForSelector("tbody tr", { timeout: 15_000 });
    await page.screenshot({ path: path.join(evidenceDir, "team-desktop.png"), fullPage: false });

    // Create a new Sales operator.
    const suffix = crypto.randomBytes(3).toString("hex").toLowerCase();
    const newEmail = `s50.sales.${suffix}@example.test`;
    await page.getByRole("button", { name: /Tambah operator|Add operator/ }).click();
    await completeStepUpIfAsked(page, password);
    const dialog = page.getByRole("dialog");
    await dialog.getByLabel(/^(Email)$/i).fill(newEmail);
    await dialog.getByLabel(/Nama tampilan|Display name/).fill(`S50 Sales ${suffix}`);
    await dialog.getByLabel(/Alasan|Reason/).fill("E2E team growth check");
    await dialog.getByRole("button", { name: /Buat operator|Create operator/ }).click();
    if (await completeStepUpIfAsked(page, password)) {
      await dialog.getByRole("button", { name: /Buat operator|Create operator/ }).click();
    }

    // The once-only receipt is masked; the raw token is never in the DOM.
    const receipt = page.getByTestId("setup-link-receipt");
    await expect(receipt).toBeVisible({ timeout: 15_000 });
    const receiptText = await receipt.textContent();
    expect(receiptText).toContain("••••");
    expect(receiptText).not.toMatch(/#token=[A-Za-z0-9]/);
    await page.screenshot({ path: path.join(evidenceDir, "team-add-receipt-desktop.png"), fullPage: false });
    await page.getByRole("button", { name: /^(Selesai|Done)$/ }).click();

    // The new operator appears in the roster.
    await expect(page.getByText(`S50 Sales ${suffix}`).first()).toBeVisible({ timeout: 10_000 });

    // Disable the new operator.
    const row = page.getByRole("row", { name: new RegExp(`S50 Sales ${suffix}`) }).first();
    await row.getByRole("button", { name: /Nonaktifkan|Disable/ }).click();
    await completeStepUpIfAsked(page, password);
    const disableDialog = page.getByRole("dialog");
    await disableDialog.getByLabel(/Alasan|Reason/).fill("E2E offboarding check");
    await disableDialog.getByRole("button", { name: /^(Ya|Yes)$/ }).click();
    if (await completeStepUpIfAsked(page, password)) {
      await disableDialog.getByRole("button", { name: /^(Ya|Yes)$/ }).click();
    }
    await expect(row.getByText(/Nonaktif|Disabled/)).toBeVisible({ timeout: 10_000 });

    // Mobile: no horizontal overflow at 390px.
    const mobileContext = await browser.newContext({ viewport: { width: 390, height: 844 } });
    const mobilePage = await mobileContext.newPage();
    await signInOperatorAccount(mobilePage, password);
    await mobilePage.goto("/operator/team");
    await expect(mobilePage.getByRole("heading", { name: /^(Tim|Team)$/ })).toBeVisible();
    // Mobile cards: role, status and the row actions are reachable without horizontal scrolling.
    await expect(mobilePage.locator("li").getByText(/^(Sales|Support|Super admin)$/).first()).toBeVisible({ timeout: 15_000 });
    await expect(mobilePage.locator("li").getByText(/^(Aktif|Active|Nonaktif|Disabled)$/).first()).toBeVisible();
    await expect(mobilePage.getByRole("button", { name: /Nonaktifkan|Disable|Aktifkan|Enable/ }).first()).toBeVisible();
    const overflow = await mobilePage.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(1);
    await mobilePage.screenshot({ path: path.join(evidenceDir, "team-mobile.png"), fullPage: false });

    await mobileContext.close();
    await context.close();
  });
});
