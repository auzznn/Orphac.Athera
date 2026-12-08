import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

test.use({ trace: "off", screenshot: "off" });

const EMAIL = "rina.utami@demo.athera.local";
const PASSWORD = process.env.ATHERA_DEMO_PASSWORD || "AtheraDemo!2026";

function localizedOrigin(baseURL: string) {
  const origin = new URL(baseURL);
  origin.hostname = "localhost";
  return origin;
}

async function signIn(page: Page, baseURL: string) {
  const origin = localizedOrigin(baseURL);
  await page.goto(new URL("/login", origin).href);
  await page.getByLabel(/Email perusahaan|Work email/).fill(EMAIL);
  await page.getByLabel(/Kata sandi|Password/).fill(PASSWORD);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await page.waitForURL((u) => !u.pathname.includes("/login"), { timeout: 60000 });
}

async function enableVirtualAuthenticator(page: Page) {
  const cdp = await page.context().newCDPSession(page);
  await cdp.send("WebAuthn.enable");
  await cdp.send("WebAuthn.addVirtualAuthenticator", {
    options: {
      protocol: "ctap2",
      transport: "internal",
      hasResidentKey: true,
      hasUserVerification: true,
      isUserVerified: true,
      automaticPresenceSimulation: true,
    },
  });
}

test.describe.configure({ mode: "serial" });

test("M20: account settings tabs and passkey register via password step-up", async ({
  page,
  baseURL,
}, testInfo) => {
  await enableVirtualAuthenticator(page);
  await signIn(page, baseURL!);
  const origin = localizedOrigin(baseURL!);
  await page.goto(new URL("/profile", origin).href);

  // Keyboard tablist: arrow navigation moves selection
  const tablist = page.getByRole("tablist", { name: /Pengaturan akun|Account settings/ });
  await expect(tablist).toBeVisible();
  const authTab = page.getByRole("tab", { name: /Autentikasi|Authentication/ });
  const sessionsTab = page.getByRole("tab", {
    name: /Sesi & perangkat|Sessions & Devices/,
  });
  await authTab.click();
  await expect(authTab).toHaveAttribute("aria-selected", "true");
  await authTab.press("ArrowRight");
  await expect(sessionsTab).toHaveAttribute("aria-selected", "true");
  await sessionsTab.press("ArrowLeft");
  await expect(authTab).toHaveAttribute("aria-selected", "true");

  // Register a passkey through the real UI: first attempt is gated by step-up
  const addPasskey = page.getByRole("button", { name: /Daftarkan passkey|Register a passkey/ });
  await expect(addPasskey).toBeVisible();
  await addPasskey.click();
  const stepUp = page.getByRole("dialog", {
    name: /Verifikasi ulang diperlukan|Re-authentication required/,
  });
  await expect(stepUp).toBeVisible();
  await stepUp.getByLabel(/Kata sandi akun|Account password/).fill(PASSWORD);
  await stepUp.getByRole("button", { name: /^(Verifikasi|Verify)$/ }).click();
  await stepUp.getByRole("button", { name: /^(Tutup|Close)$/ }).click();
  await expect(stepUp).not.toBeVisible();

  await addPasskey.click();
  await expect(page.getByText(/Passkey didaftarkan|Passkey registered/)).toBeVisible({
    timeout: 20000,
  });

  // Sessions & Devices: current device first, per-session revoke buttons
  await sessionsTab.click();
  await expect(page.getByText(/Perangkat ini|This device/).first()).toBeVisible();
  await page.evaluate(() => document.fonts.ready.then(() => true));
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.screenshot({ path: testInfo.outputPath("sessions-desktop.png") });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: testInfo.outputPath("sessions-mobile.png") });

  // Authentication tab screenshots (no secrets entered)
  await page.setViewportSize({ width: 1440, height: 900 });
  await authTab.click();
  await expect(authTab).toHaveAttribute("aria-selected", "true");
  await page.screenshot({ path: testInfo.outputPath("authentication-desktop.png") });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: testInfo.outputPath("authentication-mobile.png") });

  // Security Activity renders friendly event labels
  await page.getByRole("tab", { name: /Aktivitas keamanan|Security Activity/ }).click();
  await expect(
    page.getByText(/Sesi masuk dibuat|Sign-in session created/).first(),
  ).toBeVisible({ timeout: 20000 });
});

test("M20: passkey as step-up proof and revoking the current session", async ({
  page,
  baseURL,
}, testInfo) => {
  await enableVirtualAuthenticator(page);
  await signIn(page, baseURL!);
  const origin = localizedOrigin(baseURL!);

  // Virtual authenticators are per-page, so this page needs its own resident
  // credential before the passkey tab can prove anything. Seed it through the
  // real ceremony (password step-up then attestation via the browser API).
  const csrf = async () =>
    (await (await page.request.get(new URL("/api/auth/csrf", origin).href)).json())
      .requestToken as string;
  const post = async (path: string, data?: object) =>
    page.request.post(new URL(`/api/auth/${path}`, origin).href, {
      headers: { "X-CSRF-Token": await csrf() },
      data,
    });
  expect((await post("step-up", { method: "password", password: PASSWORD })).status()).toBe(200);
  const registration = await post("passkeys/register/options");
  expect(registration.status()).toBe(200);
  const credential = await page.evaluate(async (json: string) => {
    const publicKey = PublicKeyCredential.parseCreationOptionsFromJSON(JSON.parse(json));
    return (await navigator.credentials.create({ publicKey }) as PublicKeyCredential).toJSON();
  }, (await registration.json()).options);
  expect((await post("passkeys/register", { credential })).status()).toBe(200);

  // Fresh login: the new session has no step-up elevation, so the guarded
  // action below must demand proof.
  expect((await post("logout")).status()).toBe(200);
  await signIn(page, baseURL!);
  await page.goto(new URL("/profile", origin).href);

  const authTab = page.getByRole("tab", { name: /Autentikasi|Authentication/ });
  await authTab.click();

  // Prove possession of the credential just registered on this authenticator.
  const addPasskey = page.getByRole("button", { name: /Daftarkan passkey|Register a passkey/ });
  await addPasskey.click();
  const stepUp = page.getByRole("dialog", {
    name: /Verifikasi ulang diperlukan|Re-authentication required/,
  });
  await expect(stepUp).toBeVisible();
  await stepUp.getByRole("tab", { name: /Passkey/ }).click();
  await stepUp.getByRole("button", { name: /^(Verifikasi|Verify)$/ }).click();
  await expect(
    stepUp.getByText(/Verifikasi berhasil|Verification succeeded/),
  ).toBeVisible({ timeout: 20000 });
  await stepUp.getByRole("button", { name: /^(Tutup|Close)$/ }).click();

  // Session is now elevated. Confirm screen at 390px: passkey delete
  // confirmation (cancelled — a second registration on the same virtual
  // authenticator would collide, so elevation is exercised by the guarded
  // current-session revoke below instead).
  await page.setViewportSize({ width: 390, height: 844 });
  await page
    .getByRole("button", { name: /Hapus passkey|Remove passkey/ })
    .first()
    .click();
  const deleteDialog = page.getByRole("dialog", { name: /Hapus passkey|Remove this passkey/ });
  await expect(deleteDialog).toBeVisible();
  await deleteDialog.screenshot({ path: testInfo.outputPath("confirm-passkey-delete-390.png") });
  await deleteDialog.getByRole("button", { name: /^(Batal|Cancel)$/ }).click();

  // Revoking the current session asks for confirmation, then sends to /login.
  const sessionsTab = page.getByRole("tab", {
    name: /Sesi & perangkat|Sessions & Devices/,
  });
  await sessionsTab.click();
  const currentRow = page
    .locator("li")
    .filter({ hasText: /Perangkat ini|This device/ })
    .first();
  await currentRow.getByRole("button", { name: /Akhiri sesi|End session/ }).click();
  const revokeDialog = page.getByRole("dialog", { name: /Akhiri sesi ini|End this session/ });
  await expect(revokeDialog).toBeVisible();
  await revokeDialog.screenshot({ path: testInfo.outputPath("confirm-revoke-current-390.png") });
  await revokeDialog.getByRole("button", { name: /Akhiri sesi|End session/ }).click();
  await page.waitForURL(/\/login$/, { timeout: 20000 });
});
