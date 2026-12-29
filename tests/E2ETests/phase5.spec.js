import { test, expect } from "@playwright/test";

test.skip(!process.env.E2E_BOOTSTRAP, "Requires an isolated SQL database");

test("Giai đoạn 5: Quy định QĐ6 và Báo cáo doanh thu tháng BM5", async ({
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

  // Director updates max guests & adds future surcharge via QĐ6 UI
  const dirPage = await browser.newPage({
    baseURL: test.info().project.use.baseURL,
  });
  await login(dirPage, "director", process.env.E2E_PASSWORD);
  await btn(dirPage, "Quy định").click();
  await btn(dirPage, "Giới hạn khách").click();
  await dirPage.getByLabel("Số khách tối đa").fill("4");
  await btn(dirPage, "Xác nhận lưu").click();
  await expect(dirPage.getByRole("status")).toContainText("4 khách/phòng");

  await btn(dirPage, "Phụ thu").click();
  await btn(dirPage, "Thêm dòng").click();
  await btn(dirPage, "Xóa dòng phụ thu 1").click();
  await expect(dirPage.getByLabel("Khách thứ dòng 1")).toHaveCount(0);
  await btn(dirPage, "Thêm dòng").click();
  await btn(dirPage, "Xác nhận lưu phụ thu").click();
  await expect(dirPage.getByText(/Trùng mức phụ thu/)).toBeVisible();
  await btn(dirPage, "Hủy").click();
  await btn(dirPage, "Thêm dòng").click();
  await dirPage.getByLabel("Khách thứ dòng 1").fill("4");
  await dirPage.getByLabel("Tỷ lệ dòng 1").fill("30");
  await btn(dirPage, "Xác nhận lưu phụ thu").click();
  await expect(dirPage.getByRole("status")).toContainText("mức phụ thu mới");
  const pending = dirPage.getByRole("row").filter({hasText:"Sắp áp dụng"}).filter({hasText:"Khách thứ 4"});
  await btn(pending, "Sửa").click();
  await dirPage.getByLabel("Tỷ lệ dòng 1").fill("31");
  await btn(dirPage, "Hủy sửa").click();
  await expect(pending).toContainText("30%");
  await btn(pending, "Sửa").click();
  await dirPage.getByLabel("Tỷ lệ dòng 1").fill("32");
  await btn(dirPage, "Xác nhận lưu phụ thu").click();
  await expect(pending).toContainText("32%");
  await dirPage.close();

  // Reception generates BM5 revenue report & opens print preview
  const recPage = await browser.newPage({
    baseURL: test.info().project.use.baseURL,
  });
  await login(recPage, "reception", process.env.E2E_PASSWORD);
  await btn(recPage, "Báo cáo").click();
  await btn(recPage, "Lập báo cáo tháng").click();
  await expect(recPage.getByRole("status")).toContainText("Đã tổng hợp báo cáo");
  await btn(recPage, "Xem trước và in").click();
  await expect(recPage.getByRole("dialog")).toContainText("Báo cáo doanh thu tháng");
  await btn(recPage, "Hoàn tất").click();
  await recPage.close();
});

