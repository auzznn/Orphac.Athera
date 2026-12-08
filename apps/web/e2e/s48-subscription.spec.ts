import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import { computeTotp, ensureOperatorPassword, saveOperatorTotpKey, signInOperatorAccount, opsUrl } from "./operator-account";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S48");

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

test.describe("S48 subscription records and seat limits", () => {
  test("seat limit blocks invitation until the operator raises it", async ({ browser, baseURL }) => {
    test.setTimeout(180_000);
    fs.mkdirSync(evidenceDir, { recursive: true });
    expect(new URL(baseURL ?? "http://127.0.0.1:3200").hostname).toBe("127.0.0.1");

    const context = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const page = await context.newPage();
    const password = await ensureOperatorPassword(page);
    await signInOperatorAccount(page, password);

    // MFA enrolment if required (same flow as S47).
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
    const tenantCode = `S48${suffix}`;
    const adminEmail = `s48.admin.${suffix.toLowerCase()}@example.test`;
    await page.locator("#np-tenant-code").fill(tenantCode);
    await page.locator("#np-tenant-name").fill(`PT S48 ${suffix}`);
    await page.locator("#np-entity-code").fill(`${tenantCode}-A`);
    await page.locator("#np-entity-name").fill(`PT S48 ${suffix} Entity`);
    await page.locator("#np-legal-name").fill(`PT S48 ${suffix}`);
    await page.locator("#np-contact-name").fill("Ayu S48");
    await page.locator("#np-contact-email").fill("contact@example.test");
    await page.locator("#np-admin-email").fill(adminEmail);
    await page.locator("#np-admin-name").fill("S48 Admin");
    await page.locator("#np-reason").fill("S48 end-to-end verification");
    await page.getByRole("button", { name: /Buat workspace mitra|Create partner workspace/ }).click();
    const steppedUp = await completeStepUpIfAsked(page, password);
    if (steppedUp) {
      await page.getByRole("button", { name: /Buat workspace mitra|Create partner workspace/ }).click();
    }

    const receipt = page.getByTestId("receipt-panel");
    await expect(receipt).toBeVisible({ timeout: 20_000 });
    const setupLink = (await page.getByTestId("setup-link").textContent())?.trim() ?? "";
    expect(setupLink).toContain("/setup-account#token=");

    // The new admin redeems the link in a separate browser context and signs in.
    const adminContext = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const admin = await adminContext.newPage();
    const adminPassword = `Adm!${crypto.randomBytes(10).toString("hex")}`;
    const url = new URL(setupLink);
    await admin.goto(`/setup-account${url.hash}`);
    await admin.locator("#setup-password").fill(adminPassword);
    await admin.locator("#setup-confirm").fill(adminPassword);
    await admin.getByRole("button", { name: /Atur kata sandi|Set password/ }).click();
    await expect(admin.getByRole("heading", { name: /Akun Anda siap|Your account is ready/ })).toBeVisible({ timeout: 15_000 });
    await admin.goto("/login");
    await admin.getByLabel(/Email perusahaan|Work email/).fill(adminEmail);
    await admin.getByLabel(/Kata sandi|Password/).fill(adminPassword);
    await admin.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
    await admin.waitForURL((u) => !u.pathname.startsWith("/login"), { timeout: 20_000 });

    const workspaces = await admin.request.get("/api/workspaces");
    const workspaceBody = await workspaces.json() as { tenants: Array<{ code: string; tenantId: string; entities: Array<{ legalEntityId: string }> }> };
    const ownTenant = workspaceBody.tenants.find((t) => t.code === tenantCode)!;
    const entityId = ownTenant.entities[0].legalEntityId;
    const adminPath = `/w/${ownTenant.tenantId}/${entityId}/admin`;

    // Operator records terms with seat limit 1 — exactly the current usage (the admin).
    await page.goto(opsUrl("/operator"));
    await page.getByRole("row", { name: new RegExp(tenantCode) }).getByRole("link", { name: /^(Lihat|View)$/ }).click();
    await expect(page.getByRole("heading", { name: new RegExp(`${tenantCode} —`) })).toBeVisible();
    await page.getByRole("button", { name: /Catat ketentuan baru|Record new terms/ }).click();
    await page.locator("#sub-plan").fill("E2E Plan");
    await page.locator("#sub-price").fill("1500000");
    await page.locator("#sub-seats").fill("1");
    await page.locator("#sub-starts").fill("2026-12-01");
    await page.locator("#sub-paid").fill("2027-01-01");
    await page.locator("#sub-reason").fill("S48 verification terms");
    await page.getByRole("button", { name: /^(Catat ketentuan|Record terms)$/ }).click();
    if (await completeStepUpIfAsked(page, password)) {
      await page.getByRole("button", { name: /^(Catat ketentuan|Record terms)$/ }).click();
    }
    await expect(page.getByText(/Ketentuan tercatat|Terms recorded/)).toBeVisible({ timeout: 15_000 });
    await expect(page.getByText(/1 \/ 1/)).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "operator-subscription-desktop.png"), fullPage: true });

    // The customer admin sees the seat counter and the invite is blocked.
    await admin.goto(adminPath);
    await expect(admin.getByText(/1 \/ 1/)).toBeVisible({ timeout: 15_000 });
    await admin.screenshot({ path: path.join(evidenceDir, "customer-admin-seats-desktop.png"), fullPage: true });
    await admin.locator("#invite-email").fill(`invitee.${suffix.toLowerCase()}@example.test`);
    await admin.getByRole("button", { name: /Buat undangan|Create invitation/ }).click();
    // Invitation creation is step-up gated; the admin proves with their password then retries.
    const adminDialog = admin.getByRole("dialog");
    try {
      await adminDialog.waitFor({ state: "visible", timeout: 4_000 });
      const pw = adminDialog.locator("input[type='password']");
      if (await pw.count() > 0) {
        await pw.first().fill(adminPassword);
        await adminDialog.getByRole("button", { name: /^(Verifikasi|Verify)$/ }).click();
        const closeBtn = adminDialog.getByRole("button", { name: /^(Tutup|Close)$/ });
        await closeBtn.waitFor({ state: "visible", timeout: 10_000 });
        await closeBtn.click();
        await adminDialog.waitFor({ state: "hidden", timeout: 5_000 });
        await admin.getByRole("button", { name: /Buat undangan|Create invitation/ }).click();
      }
    } catch {
      // no dialog: the first attempt went through
    }
    await expect(admin.getByText(/sudah memakai semua kursinya|uses all its seats/)).toBeVisible({ timeout: 15_000 });
    await admin.screenshot({ path: path.join(evidenceDir, "customer-admin-seat-blocked-desktop.png"), fullPage: true });

    // Operator raises the limit to 5.
    await page.getByRole("button", { name: /Catat ketentuan baru|Record new terms/ }).click();
    await page.locator("#sub-seats").fill("5");
    await page.locator("#sub-reason").fill("Raising seat limit after verification");
    await page.getByRole("button", { name: /^(Catat ketentuan|Record terms)$/ }).click();
    await expect(page.getByText(/Ketentuan tercatat|Terms recorded/)).toBeVisible({ timeout: 15_000 });
    await expect(page.getByText(/1 \/ 5/)).toBeVisible();

    // The invite now works.
    await admin.goto(adminPath);
    await expect(admin.getByText(/1 \/ 5/)).toBeVisible({ timeout: 15_000 });
    await admin.locator("#invite-email").fill(`invitee.${suffix.toLowerCase()}@example.test`);
    await admin.getByRole("button", { name: /Buat undangan|Create invitation/ }).click();
    await expect(admin.getByText(/Tautan undangan|Invitation link|undangan dibuat|invitation created/i)).toBeVisible({ timeout: 15_000 });

    // Mobile overflow check on the operator detail.
    await page.setViewportSize({ width: 390, height: 844 });
    await page.reload();
    await expect(page.getByRole("heading", { name: new RegExp(`${tenantCode} —`) })).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "operator-subscription-mobile.png"), fullPage: true });
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
    expect(overflow).toBe(false);

    await adminContext.close();
    await context.close();
  });
});
