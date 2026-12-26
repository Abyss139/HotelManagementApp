import { test, expect } from "@playwright/test";

test.skip(!process.env.E2E_BOOTSTRAP, "Requires an isolated SQL database");

test("SEC-01 session lifetime and authorization across roles", async ({
  request,
}) => {
  const headers = { "X-Hotel-Request": "1" };
  const login = async (username) => {
    const result = await request.post("/api/session", {
      headers,
      data: { username, password: process.env.E2E_PASSWORD },
    });
    expect(result.status()).toBe(200);
    const cookie = result.headers()["set-cookie"];
    expect(cookie.includes("httponly")).toBeTruthy();
    expect(cookie.includes("samesite=strict")).toBeTruthy();
    return cookie.split(";")[0];
  };
  expect((await request.get("/api/stays")).status()).toBe(401);
  await login("director");
  for (const path of [
    "stays",
    "invoices",
    "access",
    "access/audit",
    "guests",
  ]) {
    expect((await request.get("/api/" + path)).status(), path).toBe(403);
  }
  const cookie = await login("reception");
  expect((await request.get("/api/rules")).status()).toBe(403);
  expect(
    (
      await request.post("/api/stays/1/cancel", {
        headers,
        data: { reason: "QA" },
      })
    ).status(),
  ).toBe(403);
  expect((await request.delete("/api/session")).status()).toBe(400);
  expect((await request.delete("/api/session", { headers })).status()).toBe(
    204,
  );
  expect(
    (await request.get("/api/stays", { headers: { Cookie: cookie } })).status(),
  ).toBe(401);
});

test("A11Y-01 keyboard access, focus return and empty results", async ({
  page,
}) => {
  const login = await page.request.post("/api/session", {
    headers: { "X-Hotel-Request": "1" },
    data: { username: "reception", password: process.env.E2E_PASSWORD },
  });
  expect(login.ok()).toBeTruthy();
  await page.goto("/");
  const search = page.getByRole("textbox", { name: "Số phòng" });
  await search.focus();
  await page.keyboard.type("99999");
  await expect(page.getByRole("status")).toContainText("Không tìm thấy phòng");
  await search.fill("206");
  const room = page.getByRole("button", { name: /Phòng 206 ·/ });
  await room.focus();
  await expect(room).toBeFocused();
  await page.keyboard.press("Enter");
  const dialog = page.getByRole("dialog");
  await expect(dialog).toBeVisible();
  await expect(dialog.getByRole("button", { name: "Đóng" })).toBeFocused();
  await page.keyboard.press("Escape");
  await expect(dialog).toHaveCount(0);
  await expect(room).toBeFocused();
});

test("UI-01 clean labels in all roles and cancellation confirmation", async ({
  page,
}) => {
  test.setTimeout(60000);
  const codes = /(?:BM|Q[ĐD])\s*\d+/i;
  const btn = (name) => page.getByRole("button", { name, exact: true });
  const headers = { "X-Hotel-Request": "1" };
  const api = page.request;
  async function login(username) {
    const result = await api.post("/api/session", {
      headers,
      data: { username, password: process.env.E2E_PASSWORD },
    });
    expect(result.status()).toBe(200);
    await page.goto("/");
    await expect(
      page.getByRole("heading", { name: "Sơ đồ phòng" }),
    ).toBeVisible();
  }
  async function check(menu, title) {
    await page
      .getByRole("navigation")
      .getByRole("button", { name: menu, exact: true })
      .click();
    await expect(
      page.getByRole("heading", { level: 1, name: title, exact: true }),
    ).toBeVisible();
    await expect(page.locator("body")).not.toContainText(codes);
    const current = page.locator('nav button[aria-current="page"]');
    await expect(current).toHaveAccessibleName(menu);
    await expect(current.locator("svg")).toBeVisible();
    const invalid = await page.locator("svg.symbol").evaluateAll((icons) =>
      icons.filter(
        (icon) =>
          icon.getAttribute("aria-hidden") !== "true" ||
          !icon.querySelector("path")?.getAttribute("d"),
      ).length,
    );
    expect(invalid, menu).toBe(0);
    for (const name of await page
      .locator("[aria-label]")
      .evaluateAll((nodes) => nodes.map((n) => n.getAttribute("aria-label"))))
      expect(name).not.toMatch(codes);
  }
  await login("director");
  await check("Danh mục phòng", "Danh mục phòng");
  await check("Dịch vụ", "Danh mục dịch vụ");
  await btn("Thêm dịch vụ").click();
  await expect(
    page.getByRole("heading", { name: "Thêm dịch vụ mới", exact: true }),
  ).toBeVisible();
  await check("Quy định", "Thay đổi quy định");
  await login("admin");
  await check("Quản trị", "Quản trị");
  await btn("Nhật ký").click();
  await expect(page.getByRole("table")).not.toContainText(codes);
  const admin = await page.context().storageState();
  const dir = await (await api.get("/api/access")).json();
  const rights = dir.permissions
    .filter((p) => p.roles.includes(3))
    .map((p) => p.id);
  const cancel = dir.permissions.find((p) => p.code === "cancel_stay");
  const update = (client, ids) =>
    client.put("/api/access/roles/3", { headers, data: ids });
  const manager = await page
    .context()
    .browser()
    .newContext({
      storageState: admin,
      baseURL: test.info().project.use.baseURL,
    });
  try {
    expect(
      (await update(manager.request, [...rights, cancel.id])).ok(),
    ).toBeTruthy();
    await page.context().clearCookies();
    await login("reception");
    await check("Phiếu đặt", "Phiếu đặt phòng");
    await check("Khách hàng", "Khách hàng & Lịch sử lưu trú");
    await check("Hóa đơn", "Thanh toán & Hóa đơn");
    await check("Báo cáo", "Báo cáo doanh thu tháng");
    await check("Nhập Excel", "Nhập phiếu thuê từ Excel");
    await check("Sơ đồ phòng", "Sơ đồ phòng");
    await page.getByRole("button", { name: /Phòng 404 ·/ }).click();
    await btn("Nhận phòng").click();
    await page.getByLabel("Họ tên").fill("Khách nhập nhầm");
    await page.getByLabel("Số điện thoại").fill("0908000404");
    await page.getByLabel("CCCD / Hộ chiếu").fill("QA404");
    await page.getByLabel("Địa chỉ").fill("Hà Nội");
    await btn("Xem trước phiếu thuê").click();
    await btn("Xác nhận nhận phòng").click();
    await btn("Hủy phiếu lập nhầm").click();
    await btn("Giữ phiếu").click();
    await btn("Hủy phiếu lập nhầm").click();
    await page.getByLabel("Lý do hủy").fill("Thử hoàn tác nhận nhầm phòng");
    await btn("Xác nhận hủy phiếu").click();
    await expect(page.getByRole("dialog")).toHaveCount(0);
    await page.reload();
    await expect(
      page.getByRole("button", { name: /Phòng 404 ·/ }),
    ).toContainText("Trống");
  } finally {
    expect((await update(manager.request, rights)).ok()).toBeTruthy();
    await manager.close();
  }
});
