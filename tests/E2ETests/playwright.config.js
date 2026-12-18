import { defineConfig } from "@playwright/test";

// Match RoomService.TodayVietnam() in both the Node seed data and the browser.
const hotelTimeZone = "Asia/Ho_Chi_Minh";
process.env.TZ = hotelTimeZone;
const checkDemo = process.env.HOTEL_DEMO_SMOKE === "1";

export default defineConfig({
  globalSetup: checkDemo ? undefined : "./setup.js",
  testMatch: checkDemo ? "**/demo.smoke.js" : process.env.HOTEL_ACCEPTANCE === "1"
    ? "**/acceptance.spec.js" : "**/*.spec.js",
  testIgnore: process.env.HOTEL_ACCEPTANCE === "1" ? [] : "**/acceptance.spec.js",
  use: {
    timezoneId: hotelTimeZone,
    baseURL: process.env.E2E_BASE_URL || "http://localhost:5173",
    channel: process.env.PLAYWRIGHT_CHANNEL || undefined,
    trace: checkDemo || process.env.E2E_BOOTSTRAP ? "off" : "retain-on-failure",
  },
});
