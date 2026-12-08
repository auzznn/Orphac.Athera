import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { computeTotp,
  ensureOperatorPassword,
  ensureOperatorPasswordFor,
  salesReaderKeys,
  saveOperatorTotpKey,
  saveOperatorTotpKeyFor,
  secondSuperAdminKeys,
  signInOperatorAccount,
  signInOperatorAccountFor,
  type OperatorAccountKeys, opsUrl } from "./operator-account";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S50");

async function enrolMfaIfRequired(page: Page, password: string, keys?: OperatorAccountKeys): Promise<void> {
  const mfaRequired = page.getByText(/Autentikasi multi-faktor wajib|Multi-factor authentication required/);
  // Wait briefly: the console page renders the MFA notice asynchronously after navigation,
  // so a bare isVisible() check races the render and randomly skips enrolment.
  try {
    await mfaRequired.waitFor({ state: "visible", timeout: 8_000 });
  } catch {
    return;
  }
  await enrolMfa(page, password, keys);
}

async function enrolMfa(page: Page, password: string, keys?: OperatorAccountKeys): Promise<void> {
  await page.goto(opsUrl("/profile"));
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
  if (keys) saveOperatorTotpKeyFor(keys, body.sharedKey);
  else saveOperatorTotpKey(body.sharedKey);
  await page.locator("#totp-verify").fill(computeTotp(body.sharedKey));
  await page.getByRole("button", { name: /Verifikasi & aktifkan|Verify & enable/ }).click();
  await expect(page.getByText(/Authenticator diaktifkan|Authenticator enabled/)).toBeVisible();
}

async function completeStepUpIfAsked(page: Page, password: string): Promise<boolean> {
  const dialog = page.getByRole("dialog").filter({ hasText: /Verifikasi ulang|Re-authentication|re-verification/i });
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
    await page.goto(opsUrl("/operator"));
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
    await expect(row.getByText(/Nonaktif|Disabled|^Off$/)).toBeVisible({ timeout: 10_000 });

    // Mobile: no horizontal overflow at 390px.
    const mobileContext = await browser.newContext({ viewport: { width: 390, height: 844 } });
    const mobilePage = await mobileContext.newPage();
    await signInOperatorAccount(mobilePage, password);
    await mobilePage.goto(opsUrl("/operator/team"));
    await expect(mobilePage.getByRole("heading", { name: /^(Tim|Team)$/ })).toBeVisible();
    // Mobile cards: role, status and the row actions are reachable without horizontal scrolling.
    await expect(mobilePage.locator("li").getByText(/^(Sales|Support|Super admin)$/).first()).toBeVisible({ timeout: 15_000 });
    await expect(mobilePage.locator("li").getByText(/^(Aktif|Active|Nonaktif|Disabled|Off)$/).first()).toBeVisible();
    await expect(mobilePage.getByRole("button", { name: /Nonaktifkan|Disable|Aktifkan|Enable/ }).first()).toBeVisible();
    const overflow = await mobilePage.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
    expect(overflow).toBeLessThanOrEqual(1);
    await mobilePage.screenshot({ path: path.join(evidenceDir, "team-mobile.png"), fullPage: false });

    await mobileContext.close();
    await context.close();
  });

  test("two super admins complete the promotion approval; a sales operator reads only", async ({ browser, baseURL }) => {
    test.setTimeout(360_000);
    expect(new URL(baseURL ?? "http://127.0.0.1:3200").hostname).toBe("127.0.0.1");

    // Super admin A signs in and creates a Sales operator X through the UI.
    const contextA = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const pageA = await contextA.newPage();
    const passwordA = await ensureOperatorPassword(pageA);
    await signInOperatorAccount(pageA, passwordA);
    await enrolMfaIfRequired(pageA, passwordA);
    await pageA.goto(opsUrl("/operator/team"));
    await pageA.waitForSelector("tbody tr", { timeout: 15_000 });

    const suffix = crypto.randomBytes(3).toString("hex").toLowerCase();
    const xName = `S50 Promote ${suffix}`;
    await pageA.getByRole("button", { name: /Tambah operator|Add operator/ }).click();
    await completeStepUpIfAsked(pageA, passwordA);
    const addDialog = pageA.getByRole("dialog");
    await addDialog.getByLabel(/^(Email)$/i).fill(`s50.promote.${suffix}@example.test`);
    await addDialog.getByLabel(/Nama tampilan|Display name/).fill(xName);
    await addDialog.getByLabel(/Alasan|Reason/).fill("E2E promotion flow target");
    await addDialog.getByRole("button", { name: /Buat operator|Create operator/ }).click();
    if (await completeStepUpIfAsked(pageA, passwordA)) {
      await addDialog.getByRole("button", { name: /Buat operator|Create operator/ }).click();
    }
    await expect(pageA.getByTestId("setup-link-receipt")).toBeVisible({ timeout: 15_000 });
    await pageA.getByRole("button", { name: /^(Selesai|Done)$/ }).click();
    await expect(pageA.getByText(xName).first()).toBeVisible({ timeout: 10_000 });

    // A requests super admin for X.
    const rowX = pageA.getByRole("row", { name: new RegExp(xName) }).first();
    await rowX.getByRole("button", { name: /Ajukan super admin|Request super admin/ }).click();
    await completeStepUpIfAsked(pageA, passwordA);
    const promoteDialog = pageA.getByRole("dialog");
    await promoteDialog.getByLabel(/Alasan|Reason/).fill("E2E promotion approval flow");
    await promoteDialog.getByRole("button", { name: /^(Ya|Yes)$/ }).click();
    if (await completeStepUpIfAsked(pageA, passwordA)) {
      await promoteDialog.getByRole("button", { name: /^(Ya|Yes)$/ }).click();
    }

    // A sees the pending request but NOT an Approve button on their own request (Cancel only).
    const pendingRegion = pageA.getByRole("region", { name: /Pengajuan super admin tertunda|Pending super admin requests/ });
    await expect(pendingRegion.getByText(xName)).toBeVisible({ timeout: 10_000 });
    expect(await pendingRegion.getByRole("button", { name: /^(Setujui|Approve)$/ }).count()).toBe(0);
    await expect(pendingRegion.getByRole("button", { name: /^(Batalkan|Cancel)$/ })).toBeVisible();
    await pageA.screenshot({ path: path.join(evidenceDir, "team-pending-request-desktop.png"), fullPage: false });

    // Second super admin B (CLI-provisioned) redeems setup, enrolls MFA, signs in and approves.
    const keysB = secondSuperAdminKeys();
    const contextB = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const pageB = await contextB.newPage();
    const passwordB = await ensureOperatorPasswordFor(pageB, keysB);
    await signInOperatorAccountFor(pageB, keysB, passwordB);
    await enrolMfaIfRequired(pageB, passwordB, keysB);
    await pageB.goto(opsUrl("/operator/team"));
    const pendingB = pageB.getByRole("region", { name: /Pengajuan super admin tertunda|Pending super admin requests/ });
    await expect(pendingB.getByText(xName)).toBeVisible({ timeout: 15_000 });
    await pendingB.getByRole("button", { name: /^(Setujui|Approve)$/ }).click();
    await completeStepUpIfAsked(pageB, passwordB);
    const approveDialog = pageB.getByRole("dialog");
    await approveDialog.getByLabel(/Alasan|Reason/).fill("E2E second super admin approval");
    await approveDialog.getByRole("button", { name: /^(Ya|Yes)$/ }).click();
    if (await completeStepUpIfAsked(pageB, passwordB)) {
      await approveDialog.getByRole("button", { name: /^(Ya|Yes)$/ }).click();
    }

    // X is now a Super admin in the roster.
    const rowXAfter = pageB.getByRole("row", { name: new RegExp(xName) }).first();
    await expect(rowXAfter.getByText(/^(Super admin)$/)).toBeVisible({ timeout: 15_000 });
    await expect(pendingB.getByText(xName)).toHaveCount(0);
    await pageB.screenshot({ path: path.join(evidenceDir, "team-promotion-approved-desktop.png"), fullPage: false });

    // A sales operator (CLI-provisioned) sees the team page read-only.
    const keysC = salesReaderKeys();
    const contextC = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const pageC = await contextC.newPage();
    const passwordC = await ensureOperatorPasswordFor(pageC, keysC);
    await signInOperatorAccountFor(pageC, keysC, passwordC);
    await enrolMfaIfRequired(pageC, passwordC, keysC);
    await pageC.goto(opsUrl("/operator/team"));
    await pageC.waitForSelector("tbody tr", { timeout: 15_000 });
    expect(await pageC.getByRole("button", { name: /Tambah operator|Add operator/ }).count()).toBe(0);
    expect(await pageC.getByRole("button", { name: /Nonaktifkan|Disable/ }).count()).toBe(0);
    expect(await pageC.getByRole("button", { name: /^(Setujui|Approve)$/ }).count()).toBe(0);
    // Roster content itself is visible to every operator role.
    await expect(pageC.getByText(/^(Super admin)$/).first()).toBeVisible();
    await pageC.screenshot({ path: path.join(evidenceDir, "team-sales-readonly-desktop.png"), fullPage: false });

    await contextC.close();
    await contextB.close();
    await contextA.close();
  });
});
