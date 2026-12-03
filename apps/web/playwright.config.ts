import { defineConfig } from "@playwright/test";

const apiPort = process.env.ATHERA_API_PORT ?? "5200";
const webPort = process.env.ATHERA_WEB_PORT ?? "3200";
const baseURL = process.env.PLAYWRIGHT_BASE_URL ?? `http://127.0.0.1:${webPort}`;
const storageState = {
  cookies: [],
  origins: Array.from(new Set([new URL(baseURL).origin, `http://localhost:${webPort}`])).map(
    (origin) => ({
      origin,
      localStorage: [{ name: "athera.locale", value: "id-ID" }],
    }),
  ),
};
if (![webPort, apiPort].every((p) => /^\d{1,5}$/.test(p) && Number(p) > 0 && Number(p) <= 65535)) {
  throw new Error("Invalid local test port");
}

export default defineConfig({
  testDir: "./e2e",
  timeout: 45_000,
  expect: {
    timeout: 10_000,
  },
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [["list"]],
  use: {
    baseURL,
    storageState,
    trace: "retain-on-failure",
    screenshot: "only-on-failure",
  },
  projects: [
    {
      name: "chromium",
      use: { browserName: "chromium" },
    },
  ],
  webServer: [
    {
      command: "dotnet run --project ../../src/Orphac.Athera.Api --no-build --no-launch-profile",
      url: `http://127.0.0.1:${apiPort}/api/health`,
      reuseExistingServer: false,
      timeout: 60_000,
      env: {
        ASPNETCORE_ENVIRONMENT: "Development",
        Urls: `http://127.0.0.1:${apiPort}`,
        Security__Passkeys__Origin: `http://localhost:${webPort}`,
        Security__AllowedBrowserOrigins__0: `http://127.0.0.1:${webPort}`,
        Security__AllowedBrowserOrigins__1: `http://localhost:${webPort}`,
        ConnectionStrings__Runtime:
          process.env.ConnectionStrings__Runtime ??
          "Host=127.0.0.1;Port=55433;Database=athera_dev;Username=athera_app;Password=athera_dev_local_app_pw",
      },
    },
    {
      command: `npx --no-install next start --hostname 127.0.0.1 --port ${webPort}`,
      url: `http://127.0.0.1:${webPort}/login`,
      reuseExistingServer: false,
      timeout: 60_000,
      env: {
        ATHERA_API_UPSTREAM: `http://127.0.0.1:${apiPort}`,
        ATHERA_WEB_PORT: webPort,
        NEXT_DIST_DIR: process.env.NEXT_DIST_DIR ?? ".next",
      },
    },
  ],
});
