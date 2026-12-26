import { test, expect } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  if (process.env.E2E_RECEPTION_COOKIES) {
    await page
      .context()
      .addCookies(JSON.parse(process.env.E2E_RECEPTION_COOKIES));
  }
  await page.goto("/");
  await expect(page.getByRole("button", { name: /Phòng 101 ·/ })).toBeVisible();
});

const button = (page, name) => page.getByRole("button", { name, exact: true });
const room = (page, number) =>
  page.getByRole("button", { name: new RegExp("Phòng " + number + " ·") });

async function chooseGuest(page, index, document) {
  await page.getByLabel("Tìm khách " + index).fill(document);
  await page.getByRole("button", { name: new RegExp(document) }).click();
}

test("BM6 → BM2: đặt, sửa, kiểm tra lưu trú và nhận phòng", async ({
  page,
}) => {
  await room(page, 101).click();
  await button(page, "Đặt phòng").click();
  const dialog = page.getByRole("dialog");
  await chooseGuest(page, 1, "M001");
  await dialog.getByLabel("Số khách").fill("2");
  await dialog.getByLabel("Tiền cọc").fill("50000");
  await button(page, "Xem trước").click();
  await expect(dialog).toContainText("50.000");
  await button(page, "Lưu phiếu đặt").click();
  await expect(dialog.getByRole("heading").first()).toContainText(
    "Phiếu đặt #",
  );
  const id = await dialog.getByRole("heading").first().innerText();
  await button(page, "Sửa phiếu").click();
  await dialog.getByLabel("Ghi chú").fill("Đến lúc 14h");
  await button(page, "Xem trước").click();
  await button(page, "Lưu phiếu đặt").click();
  await expect(dialog).toContainText(id);
  await expect(dialog).toContainText("Đến lúc 14h");
  await button(page, "Nhận phòng").click();
  await expect(dialog).toContainText("2/3");
  // Reproduce a quick field switch before the next frame after validation.
  const now = Date.now();
  await page.clock.install({ time: new Date(now) });
  await page.clock.pauseAt(new Date(now + 2000));
  await button(page, "Xem trước phiếu thuê").click();
  await expect(dialog).toContainText("Nhập CCCD hoặc hộ chiếu");
  await expect(dialog.getByLabel("Họ tên").first()).toHaveValue(
    "Nguyễn Minh Anh",
  );
  const lookup = dialog.getByLabel("Tìm khách 2", { exact: true });
  const secondName = dialog.getByLabel("Họ tên").nth(1);
  await expect(secondName).toBeFocused();
  await lookup.focus();
  await page.clock.runFor(35);
  await page.keyboard.insertText("M001");
  await expect(lookup).toHaveValue("M001");
  await expect(secondName).toHaveValue("");
  await page.clock.resume();
  await dialog.getByRole("button", { name: /M001/ }).click();
  await button(page, "Xem trước phiếu thuê").click();
  await expect(dialog).toContainText("Giấy tờ trùng");
  await chooseGuest(page, 2, "M002");
  await button(page, "Xem trước phiếu thuê").click();
  await button(page, "Quay lại sửa").click();
  await expect(page.getByLabel("Tìm khách 2")).toBeVisible();
  await button(page, "Xem trước phiếu thuê").click();
  await button(page, "Xác nhận nhận phòng").click();
  await expect(dialog).toContainText("Phiếu thuê PT");
  await expect(dialog).toContainText("Trần Gia Huy");
  await button(page, "Hoàn tất").click();
  await expect(room(page, 101)).toContainText("Đang thuê");
  await button(page, "Phiếu đặt").click();
  const row = page.getByRole("row").filter({ hasText: "Đến lúc 14h" });
  await expect(row).toContainText("Đã nhận");
  await row.getByRole("button").click();
  await expect(button(page, "Sửa phiếu")).toHaveCount(0);
});

test("Chặn trùng lịch, giữ dữ liệu và nhận khách trực tiếp", async ({
  page,
}) => {
  await room(page, 103).click();
  await button(page, "Đặt phòng").click();
  await chooseGuest(page, 1, "M004");
  await button(page, "Xem trước").click();
  await expect(page.getByRole("dialog")).toContainText("Trùng lịch phòng 103");
  await expect(page.getByLabel("Họ tên")).toHaveValue("Phạm Bảo Ngọc");
  await button(page, "Đóng").click();
  await room(page, 202).click();
  await button(page, "Nhận phòng").click();
  await chooseGuest(page, 1, "M002");
  await button(page, "Vẫn tiếp tục").click();
  for (let i = 0; i < 3; i++) await button(page, "Thêm khách").click();
  await expect(page.getByRole("alert")).toContainText("Khách thứ 4");
  await button(page, "Xóa khách 3").click();
  await button(page, "Xóa khách 2").click();
  await button(page, "Xem trước phiếu thuê").click();
  await button(page, "Xác nhận nhận phòng").click();
  await expect(page.getByRole("dialog")).toContainText("Đơn giá đã chốt");
  await button(page, "Hoàn tất").click();
  await expect(room(page, 202)).toContainText("Đang thuê");
});

test("BM3: giữ bộ lọc, phân biệt lịch sắp tới và hiện tại", async ({
  page,
}) => {
  const { start, end } = await page.evaluate(() => {
    const date = new Date();
    const day = (n) =>
      new Date(
        Date.UTC(date.getFullYear(), date.getMonth(), date.getDate() + n),
      )
        .toISOString()
        .slice(0, 10);
    return { start: day(5), end: day(7) };
  });
  await page.getByLabel("Số phòng").fill("102");
  await page.getByLabel("Giá từ").fill("180000");
  await expect(page.getByRole("article")).toHaveCount(0);
  await page.getByLabel("Giá từ").fill("160000");
  await page.getByLabel("Giá đến").fill("175000");
  await page.getByLabel("Ngày nhận").fill(start);
  await page.getByLabel("Ngày trả").fill(end);
  await button(page, "Danh sách").click();
  const row = page.getByRole("row").last();
  await expect(row).toContainText("Đang thuê");
  await expect(row).toContainText("Trống");
  await button(page, "Chi tiết").click();
  await button(page, "Đặt phòng").click();
  await expect(page.getByRole("dialog").getByLabel("Ngày nhận")).toHaveValue(
    start,
  );
  await button(page, "Đóng").click();
  await button(page, "Thẻ phòng").click();
  await expect(page.getByRole("article")).toHaveCount(1);
  await expect(room(page, 102)).toContainText("Hiện tại · Đang thuê");
});
