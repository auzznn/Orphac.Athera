import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import { computeTotp, ensureOperatorPassword, saveOperatorTotpKey, signInOperatorAccount, opsUrl } from "./operator-account";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S47");

/** Returns true when a step-up dialog was shown and completed. */
async function completeStepUpIfAsked(page: import("@playwright/test").Page, password: string): Promise<boolean> {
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

test.describe("S47 partner onboarding and lifecycle", () => {
  test("operator onboards a partner, admin redeems the setup link, suspend blocks, resume restores", async ({ browser, baseURL }) => {
    test.setTimeout(150_000);
    fs.mkdirSync(evidenceDir, { recursive: true });
    expect(new URL(baseURL ?? "http://127.0.0.1:3200").hostname).toBe("127.0.0.1");

    const context = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const page = await context.newPage();
    const password = await ensureOperatorPassword(page);
    await signInOperatorAccount(page, password);

    // MFA enrolment is required before the console opens.
    const mfaRequired = page.getByText(/Autentikasi multi-faktor wajib|Multi-factor authentication required/);
    if (await mfaRequired.isVisible().catch(() => false)) {
      await page.goto(opsUrl("/profile"));
      await expect(page.getByRole("heading", { name: /Profil akun|Account profile/ })).toBeVisible();
      await page.getByRole("tab", { name: /Autentikasi|Authentication/ }).click();
      const setupResponse = page.waitForResponse((response) =>
        response.url().includes("/api/auth/mfa/setup") && response.request().method() === "POST");
      await page.getByRole("button", { name: /Daftarkan authenticator|Enroll authenticator/ }).click();
      let setup = await setupResponse;
      if (setup.status() === 403) {
        await expect(page.getByRole("dialog")).toBeVisible();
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
    await expect(page.getByRole("heading", { name: /Daftarkan mitra|Onboard a partner/ })).toBeVisible();
    const suffix = crypto.randomBytes(3).toString("hex").toUpperCase();
    const tenantCode = `E2E${suffix}`;
    const adminEmail = `e2e.admin.${suffix.toLowerCase()}@example.test`;
    await page.locator("#np-tenant-code").fill(tenantCode);
    await page.locator("#np-tenant-name").fill(`PT E2E ${suffix}`);
    await page.locator("#np-entity-code").fill(`${tenantCode}-A`);
    await page.locator("#np-entity-name").fill(`PT E2E ${suffix} Entity`);
    await page.locator("#np-legal-name").fill(`PT E2E ${suffix}`);
    await page.locator("#np-contact-name").fill("Ayu E2E");
    await page.locator("#np-contact-email").fill("contact@example.test");
    await page.locator("#np-admin-email").fill(adminEmail);
    await page.locator("#np-admin-name").fill("E2E Admin");
    await page.locator("#np-reason").fill("End-to-end onboarding verification");
    await page.screenshot({ path: path.join(evidenceDir, "operator-new-partner-desktop.png"), fullPage: true });
    await page.getByRole("button", { name: /Buat workspace mitra|Create partner workspace/ }).click();

    // Mutations require recent step-up: the dialog appears automatically on first use.
    const steppedUp = await completeStepUpIfAsked(page, password);
    if (steppedUp) {
      await page.getByRole("button", { name: /Buat workspace mitra|Create partner workspace/ }).click();
    }

    // Receipt: the setup link appears once. Copy it for the admin, then mask it before screenshots.
    const receipt = page.getByTestId("receipt-panel");
    await expect(receipt).toBeVisible({ timeout: 20_000 });
    const setupLink = (await page.getByTestId("setup-link").textContent())?.trim() ?? "";
    expect(setupLink).toContain("/setup-account#token=");
    const maskedReceipt = await receipt.evaluate((el) => {
      const link = el.querySelector("[data-testid='setup-link']");
      if (link) link.textContent = "••••••••••";
    });
    void maskedReceipt;
    await page.screenshot({ path: path.join(evidenceDir, "operator-receipt-masked-desktop.png"), fullPage: true });

    // The new admin redeems the link in a separate browser context.
    const adminContext = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const admin = await adminContext.newPage();
    const adminPassword = `Adm!${crypto.randomBytes(10).toString("hex")}`;
    await admin.goto(setupLink);
    await expect(admin.getByRole("heading", { name: /Siapkan akun Anda|Set up your account/ })).toBeVisible();
    await expect(admin).toHaveURL((u) => !u.hash.includes("token="));
    await admin.locator("#setup-password").fill(adminPassword);
    await admin.locator("#setup-confirm").fill(adminPassword);
    await admin.getByRole("button", { name: /Atur kata sandi|Set password/ }).click();
    await expect(admin.getByRole("heading", { name: /Akun Anda siap|Your account is ready/ })).toBeVisible({ timeout: 15_000 });

    await admin.goto(`${new URL(setupLink).origin}/login`);
    await admin.getByLabel(/Email perusahaan|Work email/).fill(adminEmail);
    await admin.getByLabel(/Kata sandi|Password/).fill(adminPassword);
    await admin.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
    await admin.waitForURL((u) => !u.pathname.startsWith("/login"), { timeout: 20_000 });
    const workspaces = await admin.request.get("/api/workspaces");
    expect(workspaces.status()).toBe(200);
    const workspaceBody = await workspaces.json() as { tenants: Array<{ code: string; tenantId: string; entities: Array<{ legalEntityId: string }> }> };
    expect(workspaceBody.tenants.map((t) => t.code)).toContain(tenantCode);
    const ownTenant = workspaceBody.tenants.find((t) => t.code === tenantCode)!;
    const businessProbe = `/api/workspaces/${ownTenant.tenantId}/entities/${ownTenant.entities[0].legalEntityId}/admin/overview`;

    const beforeSuspend = await admin.request.get(businessProbe);
    expect(beforeSuspend.status()).toBe(200);

    // Operator suspends the workspace; the admin's next business request is blocked.
    await page.goto(opsUrl("/operator"));
    await page.getByRole("row", { name: new RegExp(tenantCode) }).getByRole("link", { name: /^(Lihat|View)$/ }).click();
    await expect(page.getByRole("heading", { name: new RegExp(`${tenantCode} —`) })).toBeVisible();
    await page.getByRole("button", { name: /^(Tangguhkan|Suspend)$/ }).click();
    const dialog = page.getByRole("dialog");
    await expect(dialog).toBeVisible();
    await dialog.locator("textarea").fill("E2E suspension verification");
    await dialog.getByRole("button", { name: /Tangguhkan workspace|Suspend workspace/ }).click();
    await expect(page.getByText(/Status workspace diperbarui|Workspace status updated/)).toBeVisible({ timeout: 15_000 });

    const blocked = await admin.request.get(businessProbe);
    expect(blocked.status()).not.toBe(200);

    // Resume restores access.
    await page.getByRole("button", { name: /^(Pulihkan|Resume)$/ }).click();
    const resumeDialog = page.getByRole("dialog");
    await resumeDialog.locator("textarea").fill("E2E resume verification");
    await resumeDialog.getByRole("button", { name: /Pulihkan workspace|Resume workspace/ }).click();
    await expect(page.getByText(/Status workspace diperbarui|Workspace status updated/)).toBeVisible({ timeout: 15_000 });
    const restored = await admin.request.get(businessProbe);
    expect(restored.status()).toBe(200);

    // No setup token is visible anywhere on the detail page.
    await expect(page.locator("main")).not.toContainText(/#token=/);
    await page.screenshot({ path: path.join(evidenceDir, "operator-partner-detail-s47-desktop.png"), fullPage: true });

    await page.setViewportSize({ width: 390, height: 844 });
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
    expect(overflow).toBe(false);

    await adminContext.close();
    await context.close();
  });
});
