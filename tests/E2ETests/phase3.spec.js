import { test, expect } from "@playwright/test";

test.skip(!process.env.E2E_BOOTSTRAP, "Requires an isolated SQL database");

test("Giai đoạn 3: BM1, BM3, BM10, BM6, BM2, BM7 và tranh chấp 2 phiên (409)", async ({
  browser,
}) => {
  test.setTimeout(90000);
  const btn = (p, name) => p.getByRole("button", { name, exact: true });
  const login = async (p, username, password) => {
    await p.goto("/");
    await p.getByLabel("Tên đăng nhập").fill(username);
    await p.getByLabel("Mật khẩu", { exact: true }).fill(password);
    await btn(p, "Đăng nhập").click();
  };

  const headers = { "X-Hotel-Request": "1" };

  // Director (role 2) adds rooms 501 & 502 via BM1
  const dirPage = await browser.newPage({
    baseURL: test.info().project.use.baseURL,
  });
  await login(dirPage, "director", process.env.E2E_PASSWORD);
  await btn(dirPage, "Danh mục phòng").click();
  await dirPage.getByLabel("Số phòng dòng 1").fill("501");
  await btn(dirPage, "Thêm dòng").click();
  await dirPage.getByLabel("Số phòng dòng 2").fill("502");
  await dirPage.getByLabel("Loại phòng dòng 2").selectOption({ index: 2 });
  await btn(dirPage, "Lưu danh mục").click();
  await expect(dirPage.getByRole("status")).toContainText("Đã lưu 2 phòng mới");
  await dirPage.close();

  // Two simultaneous reception sessions competing for room 501
  const recA = await browser.newPage({
    baseURL: test.info().project.use.baseURL,
  });
  const recB = await browser.newPage({
    baseURL: test.info().project.use.baseURL,
  });
  await login(recA, "reception", process.env.E2E_PASSWORD);
  await login(recB, "reception", process.env.E2E_PASSWORD);

  // BM10: Create guest via UI
  await btn(recA, "Khách hàng").click();
  await btn(recA, "Thêm khách hàng").click();
  await recA.getByLabel("Họ tên khách").fill("Nguyễn E2E");
  await recA.getByLabel("CCCD / Hộ chiếu khách").fill("001099887766");
  await recA.getByLabel("Số điện thoại khách").fill("0909887766");
  await recA.getByLabel("Địa chỉ khách").fill("Đà Nẵng");
  await btn(recA, "Lưu hồ sơ").click();
  await expect(recA.getByRole("status")).toContainText("Đã thêm khách hàng");

  // Both editors start with the same version. The second keeps its draft on conflict.
  await btn(recB, "Khách hàng").click();
  for (const tab of [recA, recB]) {
    await tab.getByRole("row").filter({ hasText: "001099887766" })
      .getByRole("button", { name: "Sửa" }).click();
  }
  await recA.getByLabel("Địa chỉ khách").fill("Huế");
  await btn(recA, "Lưu hồ sơ").click();
  await expect(recA.getByRole("status")).toContainText("Đã cập nhật hồ sơ");
  await recB.getByLabel("Địa chỉ khách").fill("Hà Nội");
  await btn(recB, "Lưu hồ sơ").click();
  await expect(recB.getByRole("alert")).toContainText("Hồ sơ khách đã thay đổi");
  await expect(recB.getByLabel("Địa chỉ khách")).toHaveValue("Hà Nội");
  await btn(recB, "Sơ đồ phòng").click();

  // Both sessions open room 501 check-in form simultaneously
  await btn(recA, "Sơ đồ phòng").click();
  await expect(
    recA.getByRole("button", { name: /Phòng 501 ·/ }),
  ).toBeVisible();
  await expect(
    recB.getByRole("button", { name: /Phòng 501 ·/ }),
  ).toBeVisible();

  await recA.getByRole("button", { name: /Phòng 501 ·/ }).click();
  await btn(recA, "Nhận phòng").click();
  await recA.getByLabel("Tìm khách 1").fill("001099887766");
  await recA.getByRole("button", { name: /001099887766/ }).click();

  await recB.getByRole("button", { name: /Phòng 501 ·/ }).click();
  await btn(recB, "Nhận phòng").click();
  await recB.getByLabel("Họ tên").fill("Trần Tranh Chấp");
  await recB.getByLabel("Số điện thoại").fill("0909112233");
  await recB.getByLabel("CCCD / Hộ chiếu").fill("002099112233");
  await recB.getByLabel("Địa chỉ").fill("Hà Nội");

  // Session A confirms first -> succeeds
  await btn(recA, "Xem trước phiếu thuê").click();
  await btn(recA, "Xác nhận nhận phòng").click();
  await expect(recA.getByRole("dialog")).toContainText("Phiếu thuê PT");
  await btn(recA, "Hoàn tất").click();
  await expect(
    recA.getByRole("button", { name: /Phòng 501 ·/ }),
  ).toContainText("Đang thuê");

  // Session B confirms second -> 409 Conflict, keeps guest data, allows switching to 502
  await btn(recB, "Xem trước phiếu thuê").click();
  await btn(recB, "Xác nhận nhận phòng").click();
  await expect(recB.getByRole("alert")).toBeVisible();
  await expect(recB.getByLabel("Họ tên")).toHaveValue("Trần Tranh Chấp");
  await recB.getByLabel("Chọn phòng khác").selectOption("502");
  await btn(recB, "Xem trước phiếu thuê").click();
  await btn(recB, "Xác nhận nhận phòng").click();
  await expect(recB.getByRole("dialog")).toContainText("Phiếu thuê PT");
  await btn(recB, "Hoàn tất").click();

  // Reload both pages and verify both rooms show "Đang thuê"
  await recA.reload();
  await expect(
    recA.getByRole("button", { name: /Phòng 501 ·/ }),
  ).toContainText("Đang thuê");
  await expect(
    recA.getByRole("button", { name: /Phòng 502 ·/ }),
  ).toContainText("Đang thuê");

  // BM7: Verify stay history shows the stay
  await btn(recA, "Khách hàng").click();
  await btn(recA, "Lịch sử").click();
  await expect(recA.getByRole("table")).toContainText("Nguyễn E2E");
  await expect(recA.getByRole("table")).toContainText("Chưa thanh toán");

  // Sanity check API auth
  expect((await recA.request.post("/api/rooms/batch", { headers, data: [] })).status()).toBe(403);

  await recA.close();
  await recB.close();
});
