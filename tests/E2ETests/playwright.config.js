import { defineConfig } from "@playwright/test";

// Match RoomService.TodayVietnam() in both the Node seed data and the browser.
const hotelTimeZone = "Asia/Ho_Chi_Minh";
process.env.TZ = hotelTimeZone;

export default defineConfig({
  globalSetup: "./setup.js",
  ...(process.env.HOTEL_ACCEPTANCE === "1"
    ? { testMatch: "**/acceptance.spec.js" }
    : { testIgnore: "**/acceptance.spec.js" }),
  use: {
    timezoneId: hotelTimeZone,
    baseURL: process.env.E2E_BASE_URL || "http://localhost:5173",
    channel: process.env.PLAYWRIGHT_CHANNEL || undefined,
    trace: process.env.E2E_BOOTSTRAP ? "off" : "retain-on-failure",
  },
});
