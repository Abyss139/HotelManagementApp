import base from "./playwright.config.js";
import { defineConfig } from "@playwright/test";
// Only run against the fresh LocalDB instance owned by run-local.mjs.
if (
  !process.env.HOTEL_AUDIT_LOCAL ||
  process.env.HOTEL_AUDIT_LOCAL !== base.use.baseURL ||
  !/^http:\/\/127\.0\.0\.1:\d+$/.test(base.use.baseURL) ||
  !process.env.E2E_BOOTSTRAP
)
  throw Error("Run node tests/E2ETests/run-local.mjs audit");
const channel = process.env.PLAYWRIGHT_CHANNEL;
export default defineConfig({
  ...base,
  testMatch: "**/*.audit.js",
  timeout: 25000,
  expect: { timeout: 4000 },
  workers: 1,
  reporter: [
    ["list"],
    ["json", { outputFile: "test-results/results-" + channel + ".json" }],
  ],
  projects: [{ name: channel }],
  snapshotPathTemplate: "{testDir}/audit-images/{projectName}/{arg}{ext}",
  use: {
    ...base.use,
    locale: "vi-VN",
    colorScheme: "dark",
    screenshot: "only-on-failure",
  },
});
