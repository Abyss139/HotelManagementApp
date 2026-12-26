import { randomUUID } from "node:crypto";
import { test, expect } from "@playwright/test";

test("Demo SQL: đổi mật khẩu lễ tân, xem 50 phòng và 12 kỳ báo cáo", async ({ page }) => {
  const health = await (await page.request.get("/api/health")).json();
  expect(health.mode).toBe("demo");
  const temporary = process.env.HOTEL_DEMO_PASSWORD;
  const password = randomUUID();
  const login = async (value) => {
    await page.getByLabel("Tên đăng nhập").fill("reception");
    await page.getByLabel("Mật khẩu", { exact: true }).fill(value);
    await page.getByRole("button", { name: "Đăng nhập" }).click();
  };
  await page.goto("/");
  await expect(page.getByText(/Hệ thống có lưu thay đổi/)).toBeVisible();
  await expect(page).toHaveTitle("Hotel Desk");
  await login(temporary);
  await page.getByLabel("Mật khẩu hiện tại").fill(temporary);
  await page.getByLabel("Mật khẩu mới", { exact: true }).fill(password);
  await page.getByLabel("Nhập lại mật khẩu mới").fill(password);
  await page.getByRole("button", { name: "Lưu mật khẩu" }).click();
  await login(password);
  await expect(page.getByText("Hotel Desk", { exact: true })).toBeVisible();
  await expect(page.getByRole("article")).toHaveCount(50);
  await page.getByRole("button", { name: "Báo cáo", exact: true }).click();
  await expect(page.getByRole("button", { name: "Xem / In" })).toHaveCount(12);
});
