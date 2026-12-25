import { test, expect } from "@playwright/test";
import { performance } from "node:perf_hooks";

test.skip(
  process.env.HOTEL_ACCEPTANCE !== "1",
  "Needs scripts/Seed-Demo.sql and an isolated database",
);

test("PERF-01..05 and PRINT-01 — 50 rooms, 300 historical stays", async ({
  page,
}, info) => {
  test.setTimeout(150000);
  const api = page.request;
  const headers = { "X-Hotel-Request": "1" };
  const post = async (path, data) => {
    const response = await api.post("/api/" + path, { data, headers });
    expect(response.ok(), path + " HTTP " + response.status()).toBeTruthy();
    return response;
  };
  await post("session", {
    username: "reception",
    password: process.env.E2E_PASSWORD,
  });
  const history = await (
    await api.get("/api/guests/history?page=2&pageSize=50")
  ).json();
  expect(history.total).toBeGreaterThanOrEqual(300);
  expect(history.items.length).toBe(50);
  const button = (name) => page.getByRole("button", { name, exact: true });
  const dialog = page.getByRole("dialog");
  const samples = [];
  async function measure(name, limit, action, ready) {
    const start = performance.now();
    await action();
    await ready();
    await page.evaluate(
      () =>
        new Promise((resolve) =>
          requestAnimationFrame(() =>
            requestAnimationFrame(() => resolve(true)),
          ),
        ),
    );
    const ms = Math.round(performance.now() - start);
    samples.push({ name, ms, limit });
    console.log(name, ms, "ms");
    expect.soft(ms, name).toBeLessThanOrEqual(limit);
  }
  await page.goto("/");
  await expect(page.getByRole("article")).toHaveCount(50);
  const search = page.getByLabel("Số phòng", { exact: true });
  for (const n of [101, 102, 103]) {
    await measure(
      "PERF-01",
      2000,
      () => search.fill(String(n)),
      async () => {
        await expect(page.getByRole("article")).toHaveCount(1);
        await expect(page.getByRole("article")).toContainText(String(n));
      },
    );
    await page
      .getByRole("button", { name: new RegExp("Phòng " + n + " ·") })
      .click();
    await button("Nhận phòng").click();
    await page.getByLabel("Họ tên").fill("Khách đo " + n);
    await page.getByLabel("Số điện thoại").fill("0901000" + n);
    await page.getByLabel("CCCD / Hộ chiếu").fill("QA" + n);
    await page.getByLabel("Địa chỉ").fill("Đà Nẵng");
    await measure(
      "PERF-02",
      2000,
      async () => {
        await button("Xem trước phiếu thuê").click();
        await button("Xác nhận nhận phòng").click();
      },
      () => expect(dialog).toContainText("Đơn giá đã chốt"),
    );
    await button("Hoàn tất").click();
    await measure(
      "PERF-03",
      3000,
      () => button("Khách hàng").click(),
      () => expect(page.getByRole("table").locator("tbody tr")).toHaveCount(10),
    );
    await page.getByLabel("Tìm khách hàng").fill("QA" + n);
    await measure(
      "PERF-03-SEARCH",
      3000,
      () => button("Tìm").click(),
      async () => {
        await expect(page.getByRole("table").locator("tbody tr")).toHaveCount(
          1,
        );
        await expect(page.getByRole("table")).toContainText("QA" + n);
      },
    );
    await button("Hóa đơn").click();
    await page.getByLabel("Chọn phòng " + n).check();
    await measure(
      "PERF-04",
      3000,
      () => button("Xem trước hóa đơn").click(),
      () => expect(page.getByText("Số tiền còn phải thu")).toBeVisible(),
    );
    await button("Báo cáo").click();
    await measure(
      "PERF-05",
      5000,
      () => button("Lập báo cáo tháng").click(),
      () => expect(button("Xem trước và in")).toBeVisible(),
    );
    await button("Sơ đồ phòng").click();
    const available = n + 3;
    await search.fill(String(available));
    await page
      .getByRole("button", { name: new RegExp("Phòng " + available + " ·") })
      .click();
    await button("Đặt phòng").click();
    await dialog.getByLabel("Họ tên").fill("Khách đặt " + available);
    await dialog.getByLabel("Số điện thoại").fill("0901000" + available);
    await dialog.getByLabel("CCCD / Hộ chiếu").fill("DP" + available);
    await button("Xem trước").click();
    await measure(
      "PERF-02-BOOK",
      2000,
      () => button("Lưu phiếu đặt").click(),
      () => expect(dialog).toContainText("Phiếu đặt #"),
    );
    await button("Đóng").click();
  }
  await info.attach("measurements", {
    body: JSON.stringify(samples),
    contentType: "application/json",
  });
  const stays = await (await api.get("/api/stays")).json();
  const stay = stays.find((s) => s.number === "101");
  const services = await (
    await api.get("/api/services?activeOnly=true")
  ).json();
  const water = services.find((s) => s.name === "Nước suối");
  for (let i = 0; i < 65; i++)
    await post("stays/" + stay.id + "/services", {
      serviceId: water.id,
      quantity: 1,
    });
  const invoice = await (
    await post("invoices", {
      stayIds: [stay.id],
      isOrganization: true,
      payerName: "Kiểm thử in A4",
      expectedTotal: 800000,
    })
  ).json();
  expect(invoice.services).toHaveLength(65);
  await button("Hóa đơn").click();
  await button("Hóa đơn đã lập").click();
  await page
    .getByRole("row")
    .filter({ hasText: "Kiểm thử in A4" })
    .getByRole("button")
    .click();
  await expect(dialog).toContainText("800.000");
  const print = async (file, minPages) => {
    await page.emulateMedia({ media: "print" });
    await expect(dialog).toBeVisible();
    await expect(dialog).not.toContainText(/(?:BM|Q[ĐD])\s*\d+/i);
    const pdf = await page.pdf({
      format: "A4",
      preferCSSPageSize: true,
      path: info.outputPath(file),
    });
    const pages = (pdf.toString("latin1").match(/\/Type\s*\/Page\b/g) ?? [])
      .length;
    console.log(file, pages, "pages");
    expect(pages).toBeGreaterThanOrEqual(minPages);
    await page.emulateMedia({ media: "screen" });
    await button("Hoàn tất").click();
  };
  await print("HoaDon.pdf", 2);
  await button("Báo cáo").click();
  await button("Lập báo cáo tháng").click();
  await button("Xem trước và in").click();
  await expect(dialog).toContainText("150.000");
  await print("BaoCao.pdf", 1);
});
