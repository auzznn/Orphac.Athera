import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { expect, test } from "./test-base";
import type { Page } from "@playwright/test";

const repoRoot = path.resolve(__dirname, "../../..");
const evidenceDir = path.join(repoRoot, "docs/evidence/S02/dev-console");

type DevWorkspace = {
  tenantId: string;
  code: string;
  entities: Array<{ entityId: string; code: string }>;
};

async function signIn(page: Page, email: string, password: string) {
  await page.goto("/login");
  await page.getByLabel(/Email perusahaan|Work email/).fill(email);
  await page.getByLabel(/Kata sandi|Password/).fill(password);
  await page.getByRole("button", { name: /^(Masuk|Sign in)$/ }).click();
  await expect(page).not.toHaveURL(/\/login$/);
}

test.use({ trace: "off", screenshot: "off" });
test.skip(process.env.ATHERA_DEV_CONSOLE_E2E !== "1", "Requires the opted-in fresh local sandbox");

test.describe("S02 local development console", () => {
  test("operator provisions a real login and pause/resume controls existing access", async ({ browser, baseURL }) => {
    fs.mkdirSync(evidenceDir, { recursive: true });
    const webOrigin = new URL(baseURL ?? "http://127.0.0.1:3200");
    expect(webOrigin.protocol).toBe("http:");
    expect(webOrigin.hostname).toBe("127.0.0.1");
    expect(webOrigin.username).toBe("");
    expect(webOrigin.password).toBe("");
    expect(Number(webOrigin.port || "80")).toBeGreaterThan(0);
    if (process.env.ATHERA_API_UPSTREAM) {
      const apiOrigin = new URL(process.env.ATHERA_API_UPSTREAM);
      expect(apiOrigin.protocol).toBe("http:");
      expect(apiOrigin.hostname).toBe("127.0.0.1");
      expect(apiOrigin.username).toBe("");
      expect(apiOrigin.password).toBe("");
    }
    for (const proxyName of ["HTTPS_PROXY", "https_proxy", "HTTP_PROXY", "http_proxy"]) {
      if (process.env[proxyName]) {
        expect(process.env.NO_PROXY ?? process.env.no_proxy ?? "").toMatch(/127\.0\.0\.1|localhost/);
      }
    }
    const operatorPasswordFile = process.env.ATHERA_DEV_OPERATOR_PASSWORD_FILE ?? path.join(os.homedir(), ".athera/dev-console-password");
    const operatorPassword = fs.readFileSync(operatorPasswordFile, "utf8").trim();
    const operatorContext = await browser.newContext();
    const testerContext = await browser.newContext();
    const operator = await operatorContext.newPage();
    const tester = await testerContext.newPage();

    try {
      await signIn(operator, "operator@demo.athera.local", operatorPassword);
      await operator.setViewportSize({ width: 1280, height: 800 });
      await operator.goto("/workspaces");
      await operator.getByRole("link", { name: /Konsol pengembangan|Development console/ }).click();
      await expect(operator).toHaveURL(/\/dev-admin$/);
      await expect(operator.getByRole("heading", { name: /Konsol pengembangan lokal|Local development console/ })).toBeVisible();
      await expect(operator.locator("#dev-workspace")).toBeVisible();

      await operator.screenshot({ path: path.join(evidenceDir, "desktop.png"), fullPage: true });
      await operator.setViewportSize({ width: 390, height: 844 });
      await expect(operator.getByRole("heading", { name: /Konsol pengembangan lokal|Local development console/ })).toBeVisible();
      expect(await operator.evaluate(() => document.documentElement.scrollWidth > window.innerWidth)).toBe(false);
      await operator.screenshot({ path: path.join(evidenceDir, "mobile.png"), fullPage: true });
      await operator.setViewportSize({ width: 1280, height: 800 });

      const scopeResponse = await operator.request.get("/api/dev-admin/workspaces");
      expect(scopeResponse.status()).toBe(200);
      const scope = (await scopeResponse.json()) as { workspaces: DevWorkspace[] };
      const workspace = scope.workspaces.find((item) => item.code === "NUSA") ?? scope.workspaces[0];
      const entity = workspace.entities[0];
      const alias = `pw${Date.now().toString(36).slice(-8)}`;
      const testPassword = `DevAa!${crypto.randomUUID().replaceAll("-", "")}`;

      await operator.locator("#dev-workspace").selectOption(workspace.tenantId);
      await operator.locator("#dev-entity").selectOption(entity.entityId);
      await operator.locator("#dev-alias").fill(alias);
      await operator.locator("#dev-display-name").fill("Playwright Tester");
      await operator.locator("#dev-password").fill(testPassword);

      const firstCreate = operator.waitForResponse((response) =>
        response.url().includes(`/api/dev-admin/workspaces/${workspace.tenantId}/entities/${entity.entityId}/users`)
        && response.request().method() === "POST");
      await operator.getByRole("button", { name: /Buat login uji|Create test login/ }).click();
      const attempted = await firstCreate;

      let created: { email: string };
      if (attempted.status() === 403) {
        await expect(operator.getByRole("dialog")).toBeVisible();
        await operator.getByLabel(/Kata sandi akun|Account password/).fill(operatorPassword);
        await operator.getByRole("button", { name: /^(Verifikasi|Verify)$/ }).click();
        await operator.getByRole("button", { name: /^(Tutup|Close)$/ }).click();
        const retryCreate = operator.waitForResponse((response) =>
          response.url().includes(`/api/dev-admin/workspaces/${workspace.tenantId}/entities/${entity.entityId}/users`)
          && response.request().method() === "POST");
        await operator.getByRole("button", { name: /Buat login uji|Create test login/ }).click();
        const createdResponse = await retryCreate;
        expect(createdResponse.status()).toBe(201);
        created = (await createdResponse.json()) as { email: string };
      } else {
        expect(attempted.status()).toBe(201);
        created = (await attempted.json()) as { email: string };
      }

      await expect(operator.getByText(created.email)).toBeVisible();
      const otherWorkspace = scope.workspaces.find((item) => item.tenantId !== workspace.tenantId);
      if (otherWorkspace) {
        await operator.locator("#dev-workspace").selectOption(otherWorkspace.tenantId);
        await expect(operator.getByText(created.email)).toBeVisible();
        await expect(operator.getByText(entity.code)).toBeVisible();
        await operator.locator("#dev-workspace").selectOption(workspace.tenantId);
      }
      await signIn(tester, created.email, testPassword);

      const before = await tester.request.get("/api/workspaces");
      expect(before.status()).toBe(200);
      expect((await before.json()).tenants.map((item: { tenantId: string }) => item.tenantId)).toEqual([workspace.tenantId]);
      expect((await tester.request.get(`/api/workspaces/${workspace.tenantId}/entities/${entity.entityId}`)).status()).toBe(200);

      await operator.getByRole("button", { name: /Jeda langganan|Pause subscription/ }).click();
      await operator.getByRole("dialog").getByRole("button", { name: /Jeda langganan|Pause subscription/ }).click();
      await expect(operator.getByText(/Dijeda —|Paused —/)).toBeVisible();
      await expect(operator.locator("#dev-alias")).toBeDisabled();
      await expect(operator.getByText(/Pulihkan langganan workspace ini|Resume this workspace's subscription/)).toBeVisible();

      const paused = await tester.request.get("/api/workspaces");
      expect((await paused.json()).tenants).toEqual([]);
      expect((await tester.request.get(`/api/workspaces/${workspace.tenantId}/entities/${entity.entityId}`)).status()).toBe(404);

      await operator.getByRole("button", { name: /Pulihkan langganan|Resume subscription/ }).click();
      await operator.getByRole("dialog").getByRole("button", { name: /Pulihkan langganan|Resume subscription/ }).click();
      await expect(operator.getByText(/Aktif —|Active —/)).toBeVisible();
      await expect(operator.locator("#dev-alias")).toBeEnabled();

      const restored = await tester.request.get("/api/workspaces");
      expect((await restored.json()).tenants.map((item: { tenantId: string }) => item.tenantId)).toEqual([workspace.tenantId]);
      expect((await tester.request.get(`/api/workspaces/${workspace.tenantId}/entities/${entity.entityId}`)).status()).toBe(200);
    } finally {
      await operatorContext.close();
      await testerContext.close();
    }
  });
});
