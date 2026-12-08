import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";
import { ensureOperatorPassword, saveOperatorTotpKey, signInOperatorAccount, opsUrl, opsBaseUrl} from "./operator-account";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S46");

function base32Decode(value: string): Buffer {
  const alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
  const clean = value.toUpperCase().replace(/[^A-Z2-7]/g, "");
  let bits = 0;
  let bitCount = 0;
  const bytes: number[] = [];
  for (const char of clean) {
    bits = (bits << 5) | alphabet.indexOf(char);
    bitCount += 5;
    if (bitCount >= 8) {
      bytes.push((bits >>> (bitCount - 8)) & 0xff);
      bitCount -= 8;
    }
  }
  return Buffer.from(bytes);
}

function totp(base32Secret: string, atMs = Date.now()): string {
  const counter = Math.floor(atMs / 1000 / 30);
  const message = Buffer.alloc(8);
  message.writeBigUInt64BE(BigInt(counter));
  const digest = crypto.createHmac("sha1", base32Decode(base32Secret)).update(message).digest();
  const offset = digest[digest.length - 1] & 0x0f;
  const binary = ((digest[offset] & 0x7f) << 24)
    | ((digest[offset + 1] & 0xff) << 16)
    | ((digest[offset + 2] & 0xff) << 8)
    | (digest[offset + 3] & 0xff);
  return String(binary % 1_000_000).padStart(6, "0");
}

async function enrollTotp(page: Page, password: string) {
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
  await page.locator("#totp-verify").fill(totp(body.sharedKey));
  await page.getByRole("button", { name: /Verifikasi & aktifkan|Verify & enable/ }).click();
  await expect(page.getByText(/Authenticator diaktifkan|Authenticator enabled/)).toBeVisible();
}

test.use({ trace: "off", screenshot: "off" });
test.skip(process.env.ATHERA_OPERATOR_CONSOLE_E2E !== "1", "Requires the opted-in fresh operator sandbox");

test.describe("S46 operator console", () => {
  test("operator completes MFA and reads the partner, user, and activity directories", async ({ page, baseURL }) => {
    fs.mkdirSync(evidenceDir, { recursive: true });
    const webOrigin = new URL(baseURL ?? "http://127.0.0.1:3200");
    expect(webOrigin.hostname).toBe("127.0.0.1");
    await page.setViewportSize({ width: 1280, height: 800 });
    const password = await ensureOperatorPassword(page);
    await signInOperatorAccount(page, password);
    await expect(page.getByText(/Autentikasi multi-faktor wajib|Multi-factor authentication required/)).toBeVisible();
    await enrollTotp(page, password);

    await page.goto(opsUrl("/operator"));
    await expect(page.getByRole("heading", { name: /Direktori mitra|Partner directory/ })).toBeVisible();
    await expect(page.getByRole("cell", { name: "NUSA", exact: true })).toBeVisible();
    await expect(page.getByRole("cell", { name: "SMDR", exact: true })).toBeVisible();
    await expect(page.locator("main")).not.toContainText(/passwordHash|securityStamp|protectedTicket|tokenHash/i);
    await page.screenshot({ path: path.join(evidenceDir, "operator-partners-desktop.png"), fullPage: true });

    await page.setViewportSize({ width: 390, height: 844 });
    await expect(page.getByRole("heading", { name: /Direktori mitra|Partner directory/ })).toBeVisible();
    const hasHorizontalOverflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
    expect(hasHorizontalOverflow).toBe(false);
    await page.screenshot({ path: path.join(evidenceDir, "operator-partners-mobile.png"), fullPage: true });
    await page.setViewportSize({ width: 1280, height: 800 });

    const partnersResponse = await page.request.get(`${opsBaseUrl()}/api/operator/partners`);
    expect(partnersResponse.status()).toBe(200);
    const partners = await partnersResponse.json() as { partners: Array<{ tenantId: string; code: string }> };
    const nusa = partners.partners.find((partner) => partner.code === "NUSA") ?? partners.partners[0];
    await page.goto(opsUrl(`/operator/partners/${nusa.tenantId}`));
    await expect(page.getByRole("heading", { name: new RegExp(`${nusa.code} —`) })).toBeVisible();
    await expect(page.getByRole("heading", { name: /Entitas hukum|Legal entities/ })).toBeVisible();
    await expect(page.getByRole("heading", { name: /Anggota|Members/ })).toBeVisible();
    await expect(page.locator("main")).not.toContainText(/passwordHash|securityStamp|protectedTicket|tokenHash/i);
    await page.screenshot({ path: path.join(evidenceDir, "operator-partner-detail-desktop.png"), fullPage: true });

    await page.goto(opsUrl("/operator/users"));
    await expect(page.getByRole("heading", { name: /Direktori pengguna|User directory/ })).toBeVisible();
    await expect(page.getByText("rina.utami@demo.athera.local")).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "operator-users-desktop.png"), fullPage: true });

    const usersResponse = await page.request.get(`${opsBaseUrl()}/api/operator/users?search=rina.utami`);
    expect(usersResponse.status()).toBe(200);
    const users = await usersResponse.json() as { users: Array<{ userId: string }> };
    expect(users.users.length).toBeGreaterThan(0);
    await page.goto(opsUrl(`/operator/users/${users.users[0].userId}`));
    await expect(page.getByRole("heading", { name: /Rina Utami/ })).toBeVisible();
    await expect(page.getByRole("heading", { name: /Sesi aktif|Live sessions/ })).toBeVisible();
    await expect(page.locator("main")).not.toContainText(/passwordHash|securityStamp|protectedTicket|tokenHash/i);

    await page.goto(opsUrl("/operator/activity"));
    await expect(page.getByRole("heading", { name: /Aktivitas operator|Operator activity/ })).toBeVisible();
    await expect(page.getByText(/Operator created|Operator dibuat/).first()).toBeVisible();
    await page.screenshot({ path: path.join(evidenceDir, "operator-activity-desktop.png"), fullPage: true });
  });
});
