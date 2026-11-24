import { defineConfig } from "@playwright/test";

// Isolated-ports config for the M20 account-settings run: expects the stack
// already running on scratch PG + a separate web port. Does not spawn servers.
// Port comes from PLAYWRIGHT_BASE_URL (same var the main config honours).
export default defineConfig({
  testDir: "./e2e",
  timeout: 90_000,
  expect: { timeout: 15_000 },
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [["list"]],
  use: {
    baseURL: process.env.PLAYWRIGHT_BASE_URL ?? "http://localhost:3300",
    trace: "off",
    screenshot: "off",
  },
  projects: [{ name: "chromium", use: { browserName: "chromium" } }],
});
