import { test, expect } from "@playwright/test";

test.skip(!process.env.E2E_BOOTSTRAP, "Requires an isolated SQL database");

test("Giai đoạn 4: BM8 dịch vụ, ghi phát sinh, thanh toán BM4 và lịch sử BM7", async ({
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

  // Director adds a service via BM8
  const dirPage = await browser.newPage({
    baseURL: test.info().project.use.baseURL,
  });
  await login(dirPage, "director", process.env.E2E_PASSWORD);
  await btn(dirPage, "Dịch vụ").click();
  await btn(dirPage, "Thêm dịch vụ").click();
  await dirPage.getByLabel("Tên dịch vụ").fill("Nước suối E2E");
  await dirPage.getByLabel("Đơn vị tính").fill("Chai");
  await dirPage.getByLabel("Đơn giá dịch vụ").fill("20000");
  await btn(dirPage, "Lưu dịch vụ").click();
  await expect(dirPage.getByRole("status")).toContainText("Nước suối E2E");
  await btn(dirPage, "Sửa").first().click();
  await expect(dirPage.getByRole("dialog")).toBeVisible();
  await btn(dirPage, "Hủy").click();
  await dirPage.close();

  // Reception checks in room 301, records service, checks out via BM4, verifies BM7
  const recPage = await browser.newPage({
    baseURL: test.info().project.use.baseURL,
  });
  await login(recPage, "reception", process.env.E2E_PASSWORD);
  await recPage.getByRole("button", { name: /Phòng 301 ·/ }).click();
  await btn(recPage, "Nhận phòng").click();
  await recPage.getByLabel("Họ tên").fill("Khách Thanh Toán");
  await recPage.getByLabel("Số điện thoại").fill("0908887766");
  await recPage.getByLabel("CCCD / Hộ chiếu").fill("099888777666");
  await recPage.getByLabel("Địa chỉ").fill("Đà Nẵng");
  await btn(recPage, "Xem trước phiếu thuê").click();
  await btn(recPage, "Xác nhận nhận phòng").click();
  await expect(recPage.getByRole("dialog")).toContainText("Phiếu thuê PT");

  // Record 2x Nước suối E2E (40,000 đ)
  await recPage.getByLabel("Số lượng dịch vụ").fill("2");
  await btn(recPage, "Ghi dịch vụ").click();
  await expect(recPage.getByRole("dialog")).toContainText("40.000");

  await btn(recPage, "Ghi dịch vụ").click();
  const summary = recPage.locator("summary");
  await expect(summary).toContainText("× 3");
  await summary.click();
  recPage.once("dialog", (d) => d.accept());
  await btn(recPage, "Xóa").first().click();
  await expect(summary).toContainText("× 2");

  // Jump to checkout BM4
  await btn(recPage, "Thanh toán").click();
  await btn(recPage, "Xem trước hóa đơn").click();
  await expect(recPage.getByText("240.000")).toBeVisible();
  await btn(recPage, "Xem chi tiết dịch vụ").click();
  await summary.click();
  await btn(recPage, "Sửa").click();
  await recPage.getByLabel("Số lượng mới").fill("3");
  await btn(recPage, "Lưu").click();
  await expect(recPage.getByText("260.000")).toBeVisible();
  await btn(recPage, "Xác nhận thanh toán").click();
  await expect(recPage.getByRole("dialog")).toContainText(
    "Hóa đơn thanh toán HD",
  );
  await btn(recPage, "Hoàn tất").click();

  // Verify room 301 is back to Trống
  await btn(recPage, "Sơ đồ phòng").click();
  await expect(
    recPage.getByRole("button", { name: /Phòng 301 ·/ }),
  ).toContainText("Trống");

  // Verify BM7 shows Đã thanh toán & HD
  await btn(recPage, "Khách hàng").click();
  await btn(recPage, "Lịch sử").click();
  await expect(recPage.getByRole("table")).toContainText("Khách Thanh Toán");
  await expect(recPage.getByRole("table")).toContainText("Đã thanh toán");
  await recPage
    .getByLabel("Từ ngày")
    .fill(
      new Date().toLocaleDateString("sv-SE", { timeZone: "Asia/Ho_Chi_Minh" }),
    );
  await btn(recPage, "Tra cứu").click();
  await expect(recPage.getByRole("table")).toContainText("Khách Thanh Toán");
  await btn(recPage, "Báo cáo").click();
  await btn(recPage, "Doanh thu dịch vụ").click();
  await btn(recPage, "Lập báo cáo tháng").click();
  await expect(recPage.getByRole("table")).toContainText("60.000");
  await expect(recPage.getByRole("columnheader", { name: "Tỷ lệ (%)" })).toBeVisible();
  await recPage.close();
});
