import { expect, test } from "@playwright/test";

test.use({ trace: "off", screenshot: "off" });

test("M19: registered passkey elevates a new session once", async ({ page, baseURL }) => {
  const origin = new URL(baseURL!);
  origin.hostname = "localhost";
  await page.goto(new URL("/login", origin).href);
  const cdp = await page.context().newCDPSession(page);
  await cdp.send("WebAuthn.enable");
  await cdp.send("WebAuthn.addVirtualAuthenticator", {
    options: { protocol: "ctap2", transport: "internal", hasResidentKey: true,
      hasUserVerification: true, isUserVerified: true, automaticPresenceSimulation: true },
  });

  const csrf = async () => (await (await page.request.get(new URL("/api/auth/csrf", origin).href)).json()).requestToken as string;
  const post = async (path: string, data?: object) =>
    page.request.post(new URL(`/api/auth/${path}`, origin).href, { headers: { "X-CSRF-Token": await csrf() }, data });
  const password = process.env.ATHERA_DEMO_PASSWORD ?? "AtheraDemo!2026";
  const login = () => post("login", { email: "rina.utami@demo.athera.local", password, rememberMe: false });

  expect((await login()).status()).toBe(200);
  expect((await post("passkeys/register/options")).status()).toBe(403);
  expect((await post("step-up", { method: "password", password })).status()).toBe(200);
  const registration = await post("passkeys/register/options");
  expect(registration.status()).toBe(200);
  const credential = await page.evaluate(async (json: string) => {
    const publicKey = PublicKeyCredential.parseCreationOptionsFromJSON(JSON.parse(json));
    return (await navigator.credentials.create({ publicKey }) as PublicKeyCredential).toJSON();
  }, (await registration.json()).options);
  expect((await post("passkeys/register", { credential })).status()).toBe(200);
  expect((await post("passkeys/register", { credential })).status()).toBe(400);

  expect((await post("logout")).status()).toBe(200);
  expect((await login()).status()).toBe(200);
  expect((await post("passkeys/register/options")).status()).toBe(403);
  const assertion = await post("step-up/passkey/options");
  expect(assertion.status()).toBe(200);
  const proof = await page.evaluate(async (json: string) => {
    const publicKey = PublicKeyCredential.parseRequestOptionsFromJSON(JSON.parse(json));
    return (await navigator.credentials.get({ publicKey }) as PublicKeyCredential).toJSON();
  }, (await assertion.json()).options);
  expect((await post("step-up", { method: "passkey", credential: proof })).status()).toBe(200);
  expect((await post("step-up", { method: "passkey", credential: proof })).status()).toBe(403);
  expect((await post("passkeys/register/options")).status()).toBe(200);
});
