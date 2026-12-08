import crypto from "node:crypto";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { expect, type Page } from "@playwright/test";

/**
 * S51: the operator console is a separate deployment. Console browser flows
 * navigate this origin; customer flows stay on the default baseURL. Only set
 * when the sandbox was prepared with --operator-console.
 */
export function opsBaseUrl(): string {
  return process.env.ATHERA_OPS_BASE_URL ?? "http://127.0.0.1:3300";
}

export function opsUrl(path: string): string {
  return `${opsBaseUrl()}${path}`;
}

export const OPERATOR_EMAIL = "sales.operator@demo.athera.local";
export const OPERATOR_B_EMAIL = "boss.operator@demo.athera.local";
export const OPERATOR_C_EMAIL = "reader.operator@demo.athera.local";

export interface OperatorAccountKeys {
  email: string;
  passwordFile: string;
  tokenFile: string;
  totpFile: string;
}

function keysFor(suffix: string, email: string): OperatorAccountKeys {
  const home = os.homedir();
  return {
    email,
    passwordFile: path.join(home, `.athera/operator${suffix}-e2e-password`),
    tokenFile: path.join(home, `.athera/operator${suffix}-setup-token`),
    totpFile: path.join(home, `.athera/operator${suffix}-e2e-totp-key`),
  };
}

export function defaultOperatorKeys(): OperatorAccountKeys {
  return {
    email: OPERATOR_EMAIL,
    passwordFile: process.env.ATHERA_OPERATOR_E2E_PASSWORD_FILE ?? path.join(os.homedir(), ".athera/operator-e2e-password"),
    tokenFile: process.env.ATHERA_OPERATOR_SETUP_TOKEN_FILE ?? path.join(os.homedir(), ".athera/operator-setup-token"),
    totpFile: process.env.ATHERA_OPERATOR_E2E_TOTP_FILE ?? path.join(os.homedir(), ".athera/operator-e2e-totp-key"),
  };
}

export function secondSuperAdminKeys(): OperatorAccountKeys {
  return keysFor("-b", OPERATOR_B_EMAIL);
}

export function salesReaderKeys(): OperatorAccountKeys {
  return keysFor("-c", OPERATOR_C_EMAIL);
}

/**
 * Ensures the operator account has a usable password. The account is passwordless
 * until its one-time setup link is redeemed; once redeemed, the chosen password is
 * cached locally so later specs in the same sandbox can sign in directly.
 */
export async function ensureOperatorPassword(page: Page): Promise<string> {
  return ensureOperatorPasswordFor(page, defaultOperatorKeys());
}

export async function ensureOperatorPasswordFor(page: Page, keys: OperatorAccountKeys): Promise<string> {
  const pwFile = keys.passwordFile;
  if (fs.existsSync(pwFile) && fs.readFileSync(pwFile, "utf8").trim()) {
    return fs.readFileSync(pwFile, "utf8").trim();
  }
  const token = fs.readFileSync(keys.tokenFile, "utf8").trim();
  const password = `Op!${crypto.randomBytes(12).toString("hex")}`;
  await page.goto(opsUrl(`/setup-account#token=${token}`));
  await expect(page.getByRole("heading", { name: /Siapkan akun Anda|Set up your account/ })).toBeVisible();
  await page.locator("#setup-password").fill(password);
  await page.locator("#setup-confirm").fill(password);
  await page.getByRole("button", { name: /Atur kata sandi|Set password/ }).click();
  await expect(page.getByRole("heading", { name: /Akun Anda siap|Your account is ready/ })).toBeVisible({ timeout: 15_000 });
  fs.mkdirSync(path.dirname(pwFile), { recursive: true });
  fs.writeFileSync(pwFile, password, { mode: 0o600 });
  return password;
}

export function base32Decode(value: string): Buffer {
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

export function computeTotp(base32Secret: string, atMs = Date.now()): string {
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

export function saveOperatorTotpKey(sharedKey: string): void {
  saveOperatorTotpKeyFor(defaultOperatorKeys(), sharedKey);
}

export function saveOperatorTotpKeyFor(keys: OperatorAccountKeys, sharedKey: string): void {
  fs.mkdirSync(path.dirname(keys.totpFile), { recursive: true });
  fs.writeFileSync(keys.totpFile, sharedKey, { mode: 0o600 });
}

export function readOperatorTotpKey(): string | null {
  return readOperatorTotpKeyFor(defaultOperatorKeys());
}

export function readOperatorTotpKeyFor(keys: OperatorAccountKeys): string | null {
  return fs.existsSync(keys.totpFile) ? fs.readFileSync(keys.totpFile, "utf8").trim() : null;
}

/**
 * Signs the operator in, completing the TOTP challenge when the account already
 * has an authenticator enrolled (the secret is cached locally per sandbox).
 */
export async function signInOperatorAccount(page: Page, password: string): Promise<void> {
  return signInOperatorAccountFor(page, defaultOperatorKeys(), password);
}

export async function signInOperatorAccountFor(page: Page, keys: OperatorAccountKeys, password: string): Promise<void> {
  await page.goto(opsUrl("/login"));
  await page.getByLabel(/Email perusahaan|Work email/).fill(keys.email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  const key = readOperatorTotpKeyFor(keys);
  if (key) {
    const challengeField = page.locator("#mfaCode");
    try {
      await challengeField.waitFor({ state: "visible", timeout: 6_000 });
      await challengeField.fill(computeTotp(key));
      await page.getByRole("button", { name: /Verifikasi dan masuk|Verify and sign in/ }).click();
    } catch {
      // Password-only sign-in (no MFA enrolled yet)
    }
  }
  await expect(page).toHaveURL(/\/operator$/, { timeout: 20_000 });
}
