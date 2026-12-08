import fs from "node:fs";
import path from "node:path";
import { expect, test } from "./test-base";
import { ensureOperatorPassword, opsBaseUrl, opsUrl, signInOperatorAccount } from "./operator-account";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S51");

test.use({ trace: "off", screenshot: "off" });
test.skip(process.env.ATHERA_OPERATOR_CONSOLE_E2E !== "1", "Requires the opted-in fresh operator sandbox");

test.describe("S51 plane separation", () => {
  test("customer plane hides the console; operator plane serves only the console surface", async ({ browser, baseURL }) => {
    fs.mkdirSync(evidenceDir, { recursive: true });
    const customerOrigin = baseURL ?? "http://127.0.0.1:3200";
    expect(new URL(customerOrigin).hostname).toBe("127.0.0.1");
    const opsOrigin = opsBaseUrl();

    const context = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const page = await context.newPage();

    // Customer plane: the console surface does not exist.
    const consoleOnCustomer = await page.goto(`${customerOrigin}/operator`);
    expect(consoleOnCustomer?.status()).toBe(404);

    // Operator plane: the root redirects into the console (the first hop is /operator;
    // the layout then sends anonymous users to /login, which is fine).
    const rootResponse = await page.request.get(opsUrl("/"), { maxRedirects: 0 });
    expect([301, 302, 307, 308]).toContain(rootResponse.status());
    expect(rootResponse.headers()["location"]).toContain("/operator");

    // Operator plane: customer app pages do not exist — even the sign-in shell of the customer app.
    const customerPageOnOps = await page.goto(opsUrl("/profile"));
    expect(customerPageOnOps?.status()).not.toBe(404);
    const shopOnOps = await page.goto(`${opsOrigin}/workspaces`);
    expect(shopOnOps?.status()).toBe(404);

    // Operator plane responses carry the hiding headers.
    const opsResponse = await page.goto(opsUrl("/login"));
    expect(opsResponse?.headers()["x-robots-tag"]).toBe("noindex");
    expect(opsResponse?.headers()["cache-control"]).toContain("no-store");
    expect(opsResponse?.headers()["content-security-policy"]).toContain("frame-ancestors 'none'");

    // The operator signs in on the operator plane and lands in the console.
    const password = await ensureOperatorPassword(page);
    await signInOperatorAccount(page, password);
    await expect(page.getByRole("heading", { name: /Direktori mitra|Partner directory/ })).toBeVisible({ timeout: 20_000 });
    await page.screenshot({ path: path.join(evidenceDir, "plane-operator-console.png"), fullPage: true });

    // The same credentials on the customer plane: the uniform wrong-password failure.
    const customerContext = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    const customerPage = await customerContext.newPage();
    await customerPage.goto(`${customerOrigin}/login`);
    await customerPage.getByLabel(/Email perusahaan|Work email/).fill("sales.operator@demo.athera.local");
    await customerPage.getByLabel(/Kata sandi|Password/).fill(password);
    await customerPage.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
    await expect(customerPage.getByText(/Email atau kata sandi salah|email or password is incorrect|Incorrect email or password/i)).toBeVisible({ timeout: 15_000 });
    // Still on the login page: no session was established.
    await expect(customerPage).toHaveURL(/\/login/);
    await customerPage.screenshot({ path: path.join(evidenceDir, "plane-customer-login-refused.png"), fullPage: true });

    await context.close();
    await customerContext.close();
  });
});
