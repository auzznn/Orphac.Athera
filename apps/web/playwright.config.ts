import crypto from "node:crypto";
import path from "node:path";
import { defineConfig } from "@playwright/test";

const apiPort = process.env.ATHERA_API_PORT ?? "5200";
const webPort = process.env.ATHERA_WEB_PORT ?? "3200";
const baseURL = process.env.PLAYWRIGHT_BASE_URL ?? `http://127.0.0.1:${webPort}`;
const assistantPort = process.env.ATHERA_ASSISTANT_PORT ?? "5300";
const fakeModelPort = process.env.ATHERA_FAKE_MODEL_PORT ?? "5320";
const operatorConsoleE2e = process.env.ATHERA_OPERATOR_CONSOLE_E2E === "1";
const opsApiPort = process.env.ATHERA_OPS_API_PORT ?? "5400";
const opsWebPort = process.env.ATHERA_OPS_WEB_PORT ?? "3300";
// S51: console specs drive the operator plane through this origin; it only exists
// when the e2e sandbox was prepared with --operator-console.
process.env.ATHERA_OPS_BASE_URL ??= `http://127.0.0.1:${opsWebPort}`;
const assistantKey = process.env.ATHERA_E2E_ASSISTANT_KEY ?? crypto.randomBytes(32).toString("hex");
const assistantCwd = path.resolve(__dirname, "../../services/assistant");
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
      command: `uv run --project ../../services/assistant python -m devtools.fake_model --port ${fakeModelPort}`,
      cwd: assistantCwd,
      url: `http://127.0.0.1:${fakeModelPort}/v1/models`,
      reuseExistingServer: false,
      timeout: 60_000,
    },
    {
      command: "uv run --project ../../services/assistant python -m athera_assistant",
      cwd: assistantCwd,
      url: `http://127.0.0.1:${assistantPort}/healthz`,
      reuseExistingServer: false,
      timeout: 60_000,
      env: {
        ATHERA_ASSISTANT_HOST: "127.0.0.1",
        ATHERA_ASSISTANT_PORT: assistantPort,
        ATHERA_ASSISTANT_API_BASE_URL: `http://127.0.0.1:${apiPort}`,
        ATHERA_ASSISTANT_MODEL_BASE_URL: `http://127.0.0.1:${fakeModelPort}/v1`,
        ATHERA_ASSISTANT_MODEL_NAME: "fake-model",
        ATHERA_ASSISTANT_SERVICE_KEY: assistantKey,
      },
    },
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
        // The customer plane must not hold the operator credential; e2e-fresh-db.sh exports
        // it for the operator pair, so blank the inherited value here explicitly.
        ConnectionStrings__Operator: "",
        OperatorConsole__CustomerAppBaseUrl: `http://127.0.0.1:${webPort}`,
        Assistant__ServiceUrl: `http://127.0.0.1:${assistantPort}`,
        Assistant__ServiceKey: assistantKey,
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
        ATHERA_PLANE: "customer",
        NEXT_DIST_DIR: process.env.NEXT_DIST_DIR ?? ".next",
      },
    },
    ...(operatorConsoleE2e
      ? [
          {
            command: "dotnet run --project ../../src/Orphac.Athera.Api --no-build --no-launch-profile",
            url: `http://127.0.0.1:${opsApiPort}/api/health`,
            reuseExistingServer: false,
            timeout: 60_000,
            env: {
              ASPNETCORE_ENVIRONMENT: "Development",
              Athera__Plane: "Operator",
              Urls: `http://127.0.0.1:${opsApiPort}`,
              Security__Passkeys__Origin: `http://localhost:${opsWebPort}`,
              Security__AllowedBrowserOrigins__0: `http://127.0.0.1:${opsWebPort}`,
              Security__AllowedBrowserOrigins__1: `http://localhost:${opsWebPort}`,
              ConnectionStrings__Runtime:
                process.env.ConnectionStrings__Runtime ??
                "Host=127.0.0.1;Port=55433;Database=athera_dev;Username=athera_app;Password=athera_dev_local_app_pw",
              ConnectionStrings__Operator:
                process.env.ConnectionStrings__Operator ??
                "Host=127.0.0.1;Port=55433;Database=athera_dev;Username=athera_operator;Password=athera_dev_local_operator_pw",
              OperatorConsole__BaseUrl: `http://127.0.0.1:${opsWebPort}`,
              OperatorConsole__CustomerAppBaseUrl: `http://127.0.0.1:${webPort}`,
            },
          },
          {
            command: `npx --no-install next start --hostname 127.0.0.1 --port ${opsWebPort}`,
            url: `http://127.0.0.1:${opsWebPort}/login`,
            reuseExistingServer: false,
            timeout: 60_000,
            env: {
              ATHERA_API_UPSTREAM: `http://127.0.0.1:${opsApiPort}`,
              ATHERA_WEB_PORT: opsWebPort,
              ATHERA_PLANE: "operator",
              NEXT_DIST_DIR: process.env.NEXT_DIST_DIR ?? ".next",
            },
          },
        ]
      : []),
  ],
});
