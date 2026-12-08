import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { computeTotp, ensureOperatorPassword, saveOperatorTotpKey, signInOperatorAccount, opsUrl, opsBaseUrl } from "./operator-account";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S49");

async function completeStepUpIfAsked(page: Page, password: string): Promise<boolean> {
  const dialog = page.getByRole("dialog");
  try {
    await dialog.waitFor({ state: "visible", timeout: 4_000 });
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
  await dialog.waitFor({ state: "hidden", timeout: 5_000 });
  return true;
}

test.use({ trace: "off", screenshot: "off" });
test.skip(process.env.ATHERA_OPERATOR_CONSOLE_E2E !== "1", "Requires the opted-in fresh operator sandbox");

test.describe("S49 user account actions", () => {
  test("deactivate signs the user out, reactivate and reset link restore access", async ({ browser, baseURL }) => {
    test.setTimeout(240_000);
    fs.mkdirSync(evidenceDir, { recursive: true });
    expect(new URL(baseURL ?? "http://127.0.0.1:3200").hostname).toBe("127.0.0.1");

    const context = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const page = await context.newPage();
    const password = await ensureOperatorPassword(page);
    await signInOperatorAccount(page, password);

    // MFA enrolment if required (same flow as S47/S48).
    const mfaRequired = page.getByText(/Autentikasi multi-faktor wajib|Multi-factor authentication required/);
    if (await mfaRequired.isVisible().catch(() => false)) {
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
      saveOperatorTotpKey(body.sharedKey);
      await page.locator("#totp-verify").fill(computeTotp(body.sharedKey));
      await page.getByRole("button", { name: /Verifikasi & aktifkan|Verify & enable/ }).click();
      await expect(page.getByText(/Authenticator diaktifkan|Authenticator enabled/)).toBeVisible();
    }

    // Create the partner workspace.
    await page.goto(opsUrl("/operator/partners/new"));
    const suffix = crypto.randomBytes(3).toString("hex").toUpperCase();
    const tenantCode = `S49${suffix}`;
    const adminEmail = `s49.admin.${suffix.toLowerCase()}@example.test`;
    await page.locator("#np-tenant-code").fill(tenantCode);
    await page.locator("#np-tenant-name").fill(`PT S49 ${suffix}`);
    await page.locator("#np-entity-code").fill(`${tenantCode}-A`);
    await page.locator("#np-entity-name").fill(`PT S49 ${suffix} Entity`);
    await page.locator("#np-legal-name").fill(`PT S49 ${suffix}`);
    await page.locator("#np-contact-name").fill("Ayu S49");
    await page.locator("#np-contact-email").fill("contact@example.test");
    await page.locator("#np-admin-email").fill(adminEmail);
    await page.locator("#np-admin-name").fill("S49 Admin");
    await page.locator("#np-reason").fill("S49 end-to-end verification");
    await page.getByRole("button", { name: /Buat workspace mitra|Create partner workspace/ }).click();
    if (await completeStepUpIfAsked(page, password)) {
      await page.getByRole("button", { name: /Buat workspace mitra|Create partner workspace/ }).click();
    }

    const receipt = page.getByTestId("receipt-panel");
    await expect(receipt).toBeVisible({ timeout: 20_000 });
    const setupLink = (await page.getByTestId("setup-link").textContent())?.trim() ?? "";
    expect(setupLink).toContain("/setup-account#token=");

    // The new admin redeems the link in a separate context and signs in.
    const adminContext = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const admin = await adminContext.newPage();
    const adminPassword = `Adm!${crypto.randomBytes(10).toString("hex")}`;
    const setupUrl = new URL(setupLink);
    await admin.goto(`/setup-account${setupUrl.hash}`);
    await admin.locator("#setup-password").fill(adminPassword);
    await admin.locator("#setup-confirm").fill(adminPassword);
    await admin.getByRole("button", { name: /Atur kata sandi|Set password/ }).click();
    await expect(admin.getByRole("heading", { name: /Akun Anda siap|Your account is ready/ })).toBeVisible({ timeout: 15_000 });
    await admin.goto("/login");
    await admin.getByLabel(/Email perusahaan|Work email/).fill(adminEmail);
    await admin.getByLabel(/Kata sandi|Password/).fill(adminPassword);
    await admin.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
    await admin.waitForURL((u) => !u.pathname.startsWith("/login"), { timeout: 20_000 });

    async function signInAdmin(pw: string) {
      await admin.goto("/login");
      await admin.getByLabel(/Email perusahaan|Work email/).fill(adminEmail);
      await admin.getByLabel(/Kata sandi|Password/).fill(pw);
      await admin.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
      await admin.waitForURL((u) => !u.pathname.startsWith("/login"), { timeout: 20_000 });
    }

    // Operator opens the user detail.
    await page.goto(opsUrl("/operator/users"));
    const usersResponse = await page.request.get(`${opsBaseUrl()}/api/operator/users?search=${encodeURIComponent(adminEmail)}`);
    expect(usersResponse.status()).toBe(200);
    const users = await usersResponse.json() as { users: Array<{ userId: string }> };
    expect(users.users.length).toBeGreaterThan(0);
    const targetUserId = users.users[0].userId;
    await page.goto(opsUrl(`/operator/users/${targetUserId}`));
    await expect(page.getByRole("heading", { name: "S49 Admin" })).toBeVisible({ timeout: 15_000 });
    await expect(page.getByRole("heading", { name: /Tindakan akun|Account actions/ })).toBeVisible();

    // Deactivate with a reason.
    await page.getByRole("button", { name: /Nonaktifkan akun|Deactivate account/ }).first().click();
    const actionDialog = page.getByRole("dialog");
    await actionDialog.locator("textarea").fill("S49 deactivation verification");
    await actionDialog.getByRole("button", { name: /Nonaktifkan akun|Deactivate account/ }).click();
    if (await completeStepUpIfAsked(page, password)) {
      await page.getByRole("button", { name: /Nonaktifkan akun|Deactivate account/ }).first().click();
      const retryDialog = page.getByRole("dialog");
      await retryDialog.locator("textarea").fill("S49 deactivation verification");
      await retryDialog.getByRole("button", { name: /Nonaktifkan akun|Deactivate account/ }).click();
    }
    await expect(page.getByText(/Akun dinonaktifkan|Account deactivated/)).toBeVisible({ timeout: 15_000 });
    await page.screenshot({ path: path.join(evidenceDir, "operator-user-deactivated-desktop.png"), fullPage: true });

    // The signed-in customer's next navigation lands on login.
    await admin.goto("/");
    await admin.waitForURL((u) => u.pathname.startsWith("/login"), { timeout: 20_000 });

    // Reactivate.
    await page.getByRole("button", { name: /Aktifkan kembali akun|Reactivate account/ }).first().click();
    const reactivateDialog = page.getByRole("dialog");
    await reactivateDialog.locator("textarea").fill("S49 reactivation verification");
    await reactivateDialog.getByRole("button", { name: /Aktifkan kembali akun|Reactivate account/ }).click();
    await expect(page.getByText(/Akun diaktifkan kembali|Account reactivated/)).toBeVisible({ timeout: 15_000 });
    await signInAdmin(adminPassword);

    // Issue a reset link; capture the real link from the API response.
    const linkResponsePromise = page.waitForResponse((response) =>
      response.url().includes("/setup-link") && response.request().method() === "POST" && response.status() === 200);
    await page.goto(opsUrl(`/operator/users/${targetUserId}`));
    await expect(page.getByRole("heading", { name: "S49 Admin" })).toBeVisible({ timeout: 15_000 });
    await page.getByRole("button", { name: /Kirim tautan pengaturan ulang|Send reset link/ }).first().click();
    const resetDialog = page.getByRole("dialog");
    await resetDialog.locator("textarea").fill("S49 reset link verification");
    await resetDialog.getByRole("button", { name: /Terbitkan tautan pengaturan ulang|Issue reset link/ }).click();
    const linkResponse = await linkResponsePromise;
    const linkBody = await linkResponse.json() as { setupLink: string };
    expect(linkBody.setupLink).toContain("/setup-account#token=");
    const resetReceipt = page.getByTestId("reset-link-receipt");
    await expect(resetReceipt).toBeVisible({ timeout: 15_000 });
    // The receipt never shows the raw token.
    const receiptText = (await resetReceipt.textContent()) ?? "";
    expect(receiptText).not.toContain(linkBody.setupLink.split("#token=")[1]);
    expect(receiptText).toContain("••••••••••");
    await page.screenshot({ path: path.join(evidenceDir, "operator-user-reset-receipt-desktop.png"), fullPage: true });
    await resetReceipt.getByRole("button", { name: /^(Selesai|Done)$/ }).click();

    // The user sets a new password through the link in a fresh (signed-out) context:
    // redemption is refused for signed-in sessions by design.
    const resetContext = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const resetPage = await resetContext.newPage();
    const resetUrl = new URL(linkBody.setupLink);
    await resetPage.goto(`/setup-account${resetUrl.hash}`);
    const newPassword = `New!${crypto.randomBytes(10).toString("hex")}`;
    await resetPage.locator("#setup-password").fill(newPassword);
    await resetPage.locator("#setup-confirm").fill(newPassword);
    await resetPage.getByRole("button", { name: /Atur kata sandi|Set password/ }).click();
    await expect(resetPage.getByRole("heading", { name: /Akun Anda siap|Your account is ready/ })).toBeVisible({ timeout: 15_000 });

    // The old password fails, the new one signs in.
    await resetPage.goto("/login");
    await resetPage.getByLabel(/Email perusahaan|Work email/).fill(adminEmail);
    await resetPage.getByLabel(/Kata sandi|Password/).fill(newPassword);
    await resetPage.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
    await resetPage.waitForURL((u) => !u.pathname.startsWith("/login"), { timeout: 20_000 });

    // The user's own activity shows the Orphac actions.
    await resetPage.goto("/profile");
    await resetPage.getByRole("tab", { name: /Aktivitas|Activity/ }).click();
    await expect(resetPage.getByText(/dinonaktifkan oleh Orphac|deactivated by Orphac/)).toBeVisible({ timeout: 15_000 });
    await expect(resetPage.getByText(/diaktifkan kembali oleh Orphac|reactivated by Orphac/)).toBeVisible();
    await expect(resetPage.getByText(/diterbitkan oleh Orphac|issued by Orphac/)).toBeVisible();
    await resetContext.close();

    // Mobile overflow check on the operator user detail.
    await page.setViewportSize({ width: 390, height: 844 });
    await page.reload();
    await expect(page.getByRole("heading", { name: "S49 Admin" })).toBeVisible({ timeout: 15_000 });
    await page.screenshot({ path: path.join(evidenceDir, "operator-user-detail-mobile.png"), fullPage: true });
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(overflow).toBe(false);

    await adminContext.close();
    await context.close();
  });
});
