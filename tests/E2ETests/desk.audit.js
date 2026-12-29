import { test, expect } from "@playwright/test";

const button = (p, name) => p.getByRole("button", { name, exact: true });
const post = (p, path, data) =>
  p.request.post("/api/" + path, { headers: { "X-Hotel-Request": "1" }, data });
async function json(response) {
  const r = await response;
  expect(r.ok(), r.url() + " HTTP " + r.status()).toBeTruthy();
  return r.json();
}
const get = (p, path) => json(p.request.get("/api/" + path));
function date(offset = 0) {
  const d = new Date();
  d.setDate(d.getDate() + offset);
  return d.toLocaleDateString("sv-SE", { timeZone: "Asia/Ho_Chi_Minh" });
}
async function desk(page) {
  await page
    .context()
    .addCookies(JSON.parse(process.env.E2E_RECEPTION_COOKIES));
  await page.goto("/");
  await expect(button(page, "Hóa đơn")).toBeVisible();
}
function guest(n) {
  return {
    name: "Khách " + n,
    document: "012000000" + n,
    phone: "0900000" + n,
    address: "Địa chỉ " + n,
    guestTypeId: 1,
  };
}
async function stay(p, n) {
  const room = (await get(p, "rooms")).find(
    (r) => String(r.number) === String(n),
  );
  return json(
    post(p, "stays", {
      roomId: room.id,
      start: date(),
      end: date(2),
      guests: [guest(n)],
    }),
  );
}
const choose = (p, n) =>
  p.getByLabel("Chọn phòng " + n, { exact: true }).click();
const confirm = (p) => button(p, "Xác nhận thanh toán");
async function preview(p) {
  await button(p, "Xem trước hóa đơn").click();
  await expect(confirm(p)).toBeVisible();
}
async function save(p) {
  const [res] = await Promise.all([
    p.waitForResponse(
      (r) =>
        r.url().endsWith("/api/invoices") && r.request().method() === "POST",
    ),
    confirm(p).click(),
  ]);
  const created = await json(res);
  const stored = await get(p, "invoices/" + created.id);
  await expect(p.getByRole("dialog")).toContainText(stored.code);
  return stored;
}
for (const [a, b] of [
  [201, 202],
  [204, 203],
]) {
  test(
    "INV-" + a + " đổi phòng " + a + " → " + b + " sau xem trước",
    async ({ page }) => {
      await desk(page);
      const old = await stay(page, a),
        current = await stay(page, b);
      await page.reload();
      await button(page, "Hóa đơn").click();
      await choose(page, a);
      await preview(page);
      await choose(page, a);
      await choose(page, b);
      await expect(confirm(page)).toHaveCount(0);
      await preview(page);
      const stored = await save(page);
      console.log(
        a,
        b,
        stored.lines.map((l) => l.roomNumber),
        stored.payerName,
        stored.payerAddress,
      );
      expect(stored.lines.map((l) => l.stayId)).toEqual([current.id]);
      expect((await get(page, "stays")).map((s) => s.id)).toContain(old.id);
      expect([stored.payerName, stored.payerAddress]).toEqual([
        guest(b).name,
        guest(b).address,
      ]);
    },
  );
}
test("INV-SINGLE trả trong ngày, đúng khách, một ngày tiền phòng", async ({
  page,
}) => {
  await desk(page);
  const s = await stay(page, 205);
  await page.reload();
  await button(page, "Hóa đơn").click();
  await choose(page, 205);
  await preview(page);
  const inv = await save(page);
  expect(inv).toMatchObject({
    payerName: guest(205).name,
    payerAddress: guest(205).address,
    serviceTotal: 0,
    lines: [{ stayId: s.id, days: 1 }],
  });
  expect(inv.paymentDate.slice(0, 10)).toBe(date());
});
test("INV-MIX hai khách độc lập cần xác nhận người trả chung", async ({
  page,
}) => {
  await desk(page);
  await stay(page, 301);
  await stay(page, 302);
  await page.reload();
  await button(page, "Hóa đơn").click();
  await choose(page, 301);
  await choose(page, 302);
  const result = page.waitForResponse((r) =>
    r.url().endsWith("/invoices/preview"),
  );
  await button(page, "Xem trước hóa đơn").click();
  await result;
  await expect(
    page
      .getByRole("heading", { name: /Bảng kê xem trước/ })
      .or(page.getByRole("alert")),
  ).toBeVisible();
  await expect(page.getByRole("alert")).toContainText("khách khác nhau");
  await expect(confirm(page)).toHaveCount(0);
  await page
    .getByRole("checkbox", { name: /Cơ quan thanh toán chung/ })
    .check();
  await page
    .getByLabel("Tên cơ quan", { exact: true })
    .fill("Công ty đoàn 301");
  await page.getByLabel("Địa chỉ cơ quan", { exact: true }).fill("Hà Nội");
  await preview(page);
  const inv = await save(page);
  expect(inv.payerName).toBe("Công ty đoàn 301");
  expect(inv.payerAddress).toBe("Hà Nội");
  expect(inv.lines.map((l) => l.roomNumber).sort()).toEqual(["301", "302"]);
});
test("INV-LOCK tên, địa chỉ, ngày chỉ đọc", async ({ page }) => {
  await desk(page);
  await button(page, "Hóa đơn").click();
  await choose(page, 102);
  await preview(page);
  for (const label of [
    "Khách hàng / Cơ quan",
    "Địa chỉ thanh toán",
    "Ngày thanh toán",
  ]) {
    const field = page.getByLabel(label, { exact: true });
    expect.soft(await field.isEditable(), label).toBe(false);
  }
});
test("INV-RACE phản hồi xem trước cũ về sau khi đổi phòng", async ({
  page,
}) => {
  await desk(page);
  await stay(page, 303);
  await page.reload();
  await button(page, "Hóa đơn").click();
  let release;
  const ready = new Promise((r) => {
    release = r;
  });
  await page.route("**/api/invoices/preview", async (route) => {
    const res = await route.fetch();
    await ready;
    await route.fulfill({ response: res });
  });
  await choose(page, 102);
  const req = page.waitForRequest("**/api/invoices/preview");
  await button(page, "Xem trước hóa đơn").click();
  await req;
  const done = page.waitForResponse("**/api/invoices/preview");
  const locked = await page.getByLabel("Chọn phòng 102").isDisabled();
  try {
    if (!locked) {
      await choose(page, 102);
      await choose(page, 303);
    }
  } finally {
    release();
  }
  await done;
  await expect(button(page, "Xem trước hóa đơn")).toBeEnabled();
  if (locked) {
    await expect(confirm(page)).toBeVisible();
    await choose(page, 102);
    await choose(page, 303);
  }
  await expect(confirm(page)).toHaveCount(0);
  await preview(page);
  await expect(page.getByLabel("Khách hàng / Cơ quan")).toHaveValue(
    guest(303).name,
  );
});
test("INV-NONE không chọn phòng", async ({ page }) => {
  await desk(page);
  await button(page, "Hóa đơn").click();
  await expect(button(page, "Xem trước hóa đơn")).toBeDisabled();
  await expect(confirm(page)).toHaveCount(0);
});
for (const tz of [
  "Asia/Ho_Chi_Minh",
  "UTC",
  "America/Los_Angeles",
  "Asia/Tokyo",
]) {
  test.describe(tz, () => {
    test.use({ timezoneId: tz });
    test("TZ ngày khách sạn ở hai phía nửa đêm", async ({ page }) => {
      for (const [hour, expected] of [
        [16, "2026-12-19"],
        [17, "2026-12-20"],
      ]) {
        await page.clock.setFixedTime(
          new Date("2026-12-19T" + hour + ":30:00Z"),
        );
        await desk(page);
        await button(page, "Hóa đơn").click();
        expect
          .soft(
            await page.getByLabel("Ngày thanh toán").inputValue(),
            hour + "h UTC",
          )
          .toBe(expected);
      }
    });
  });
}
test("TZ-OPEN qua nửa đêm khi giữ màn hình hóa đơn", async ({ page }) => {
  await page.clock.setFixedTime(new Date("2026-12-19T16:59:00Z"));
  await desk(page);
  await button(page, "Hóa đơn").click();
  await page.clock.setFixedTime(new Date("2026-12-19T17:01:00Z"));
  await choose(page, 102);
  const request = page.waitForRequest("**/api/invoices/preview");
  await button(page, "Xem trước hóa đơn").click();
  expect((await request).postDataJSON().paymentDate).toBe("2026-12-20");
});

async function customers(page, history = false) {
  await desk(page);
  await button(page, "Khách hàng").click();
  if (history) await button(page, "Lịch sử").click();
  await expect(page.getByRole("table")).toBeVisible();
}
test("REC-HISTORY khoảng ngày sai → tìm thành công → xóa lỗi", async ({
  page,
}) => {
  await customers(page, true);
  await page.getByLabel("Tìm lịch sử lưu trú").fill("M003");
  await page.getByLabel("Từ ngày").fill(date(2));
  await page.getByLabel("Đến ngày").fill(date(-1));
  await button(page, "Tra cứu").click();
  await expect(page.getByRole("alert")).toContainText("Đến ngày");
  await page.getByLabel("Từ ngày").fill(date(-1));
  await page.getByLabel("Tìm lịch sử lưu trú").fill("M003");
  const [res] = await Promise.all([
    page.waitForResponse(
      (r) => r.url().includes("/guests/history?") && r.url().includes("q=M003"),
    ),
    button(page, "Tra cứu").click(),
  ]);
  expect(res.ok()).toBe(true);
  expect((await res.json()).items.length).toBeGreaterThan(0);
  await expect(page.getByRole("table")).toContainText("M003");
  await expect(page.getByRole("alert")).toHaveCount(0, { timeout: 1200 });
});
test("REC-DIR lỗi tạm thời → tra cứu lại hồ sơ", async ({ page }) => {
  await customers(page);
  const initial = page.getByLabel("Tìm khách hàng");
  await initial.fill("M001");
  await initial.press("Enter");
  await expect(page.getByRole("table")).toContainText("M001");
  await page.route(
    "**/api/guests?**q=RETRY**",
    (r) => r.fulfill({ status: 503, json: { message: "Tạm ngắt thử nghiệm" } }),
    { times: 1 },
  );
  const q = page.getByLabel("Tìm khách hàng");
  await q.fill("RETRY");
  await q.press("Enter");
  await expect(page.getByRole("alert")).toBeVisible();
  await q.fill("M002");
  const [r] = await Promise.all([
    page.waitForResponse((r) => r.url().includes("q=M002")),
    q.press("Enter"),
  ]);
  expect(r.ok()).toBeTruthy();
  await expect(page.getByRole("table")).toContainText("M002");
  await expect(page.getByRole("table")).not.toContainText("M001");
  await expect(page.getByRole("alert")).toHaveCount(0, { timeout: 1200 });
});
for (const history of [true, false]) {
  test(
    "EMPTY-" +
      (history ? "HISTORY" : "DIR") +
      " tìm thủ công chỉ với khoảng trắng",
    async ({ page }) => {
      await customers(page, history);
      const q = page.getByLabel(
        history ? "Tìm lịch sử lưu trú" : "Tìm khách hàng",
      );
      await q.fill("   ");
      await q.press("Enter");
      if (history) await expect(page.getByRole("alert")).toHaveCount(0);
      else await expect(page.getByRole("alert")).toBeVisible({ timeout: 1200 });
    },
  );
}
test("FILTER từ khóa hợp lệ, khoảng ngày bằng nhau", async ({ page }) => {
  await customers(page, true);
  await page.getByLabel("Tìm lịch sử lưu trú").fill("M003");
  await page.getByLabel("Từ ngày").fill(date(-1));
  await page.getByLabel("Đến ngày").fill(date(-1));
  const [r] = await Promise.all([
    page.waitForResponse(
      (r) => r.url().includes("from=") && r.url().includes("to="),
    ),
    button(page, "Tra cứu").click(),
  ]);
  expect(r.ok()).toBe(true);
  await expect(page.getByRole("table")).toContainText("M003");
  await expect(page.getByRole("alert")).toHaveCount(0);
});
for (const [id, n, patch, allowed] of [
  ["DOC-EMPTY", 701, { document: "  " }, false],
  ["PHONE-EMPTY", 702, { phone: "" }, false],
  ["PHONE-ALPHA", 703, { phone: "09000a0000" }, false],
  ["DOC-SHORT", 704, { document: "1" }, false],
  ["DOC-LONG", 705, { document: "1".repeat(21) }, false],
  ["DOC-VALID", 706, {}, true],
  ["PHONE-VN", 707, { phone: "+84901234567" }, true],
  ["PHONE-SHORT", 708, { phone: "01234567" }, false],
]) {
  test(id + " hồ sơ khách nội địa", async ({ page }) => {
    await desk(page);
    const data = { ...guest(n), ...patch };
    const res = await post(page, "guests", data);
    const rows = await get(page, "guests?q=" + encodeURIComponent(data.name));
    const saved = rows.items.some((row) => row.name === data.name);
    console.log(id, res.status(), saved);
    expect.soft(saved).toBe(allowed);
    if (allowed) expect(res.ok()).toBe(true);
    else expect(res.status()).toBe(400);
  });
}
for (const [room, delta] of [
  [401, -1],
  [402, 0],
  [403, 1],
]) {
  test(
    "RES-" + room + " đặt phòng, chênh lệch ngày " + delta,
    async ({ page }) => {
      await desk(page);
      const roomId = (await get(page, "rooms")).find(
        (r) => r.number === String(room),
      ).id;
      const r = await post(page, "reservations", {
        roomId,
        start: date(2),
        end: date(2 + delta),
        count: 1,
        deposit: 0,
        guest: guest(room),
      });
      if (delta > 0) expect(r.ok()).toBeTruthy();
      else expect(r.status()).toBe(400);
      expect(
        (await get(page, "reservations")).some(
          (item) => item.roomId === roomId,
        ),
      ).toBe(delta > 0);
    },
  );
}
async function login(page, username) {
  const res = await post(page, "session", {
    username,
    password: process.env.E2E_PASSWORD,
  });
  expect(res.ok()).toBeTruthy();
}
test("SVC-ZERO có nước suối trong danh mục nhưng chưa ghi sử dụng", async ({
  page,
}) => {
  await login(page, "admin");
  const water = await json(
    post(page, "services", { name: "Nước suối", unit: "Chai", price: 10000 }),
  );
  await page.context().clearCookies();
  await desk(page);
  const s = await stay(page, 404);
  await page.reload();
  await page.getByRole("button", { name: /Phòng 404 ·/ }).click();
  await page
    .getByRole("dialog")
    .getByRole("button", { name: /Khách 404/ })
    .click();
  await expect(page.getByLabel("Chọn dịch vụ")).toHaveValue(String(water.id));
  await expect(page.getByLabel("Số lượng dịch vụ")).toHaveValue("1");
  expect(await get(page, "stays/" + s.id + "/services")).toEqual([]);
  await button(page, "Thanh toán").click();
  await preview(page);
  const invoice = await save(page);
  expect(invoice.serviceTotal).toBe(0);
  expect(invoice.services).toEqual([]);
});
for (const role of ["login", "admin"]) {
  test(
    "PW-" + role + " hiển thị và ẩn lại mật khẩu bằng bàn phím",
    async ({ page }) => {
      if (role === "admin") await login(page, role);
      await page.goto("/");
      if (role === "admin") {
        await button(page, "Quản trị").click();
        await button(page, "Tạo tài khoản").click();
      }
      const input = page.getByLabel(
        role === "admin" ? "Mật khẩu tạm" : "Mật khẩu",
        { exact: true },
      );
      await expect(input).toHaveAttribute("type", "password");
      const toggle = page.getByRole("button", {
        name: /(hiện|xem|hiển thị).*mật khẩu/i,
      });
      await expect(toggle).toBeVisible({ timeout: 1000 });
      await toggle.focus();
      await page.keyboard.press("Enter");
      await expect(input).toHaveAttribute("type", "text");
      await page.keyboard.press("Enter");
      await expect(input).toHaveAttribute("type", "password");
    },
  );
}
test("TITLE-PROD nhận biết môi trường qua tab", async ({ page }) => {
  await desk(page);
  expect((await get(page, "health")).mode).toBe("production");
  expect(await page.title()).toMatch(/production/i);
});
for (const w of [320, 390, 768, 1366]) {
  test("VIS-" + w + " bố cục tìm kiếm và bộ lọc", async ({ page }) => {
    await page.setViewportSize({ width: w, height: 840 });
    await customers(page);
    for (const tab of ["directory", "history"]) {
      if (tab === "history") await button(page, "Lịch sử").click();
      const bar = page.locator(".tools");
      await expect(bar).toBeVisible();
      const metrics = await bar.evaluate((el) => {
        const box = el.getBoundingClientRect();
        const controls = Array.from(el.querySelectorAll("input,button"), (e) =>
          e.getBoundingClientRect(),
        );
        const [input] = controls;
        const icon = el.querySelector(".search svg").getBoundingClientRect();
        return {
          inside: controls.every(
            (b) =>
              b.left >= box.left &&
              b.right <= box.right &&
              b.top > box.top &&
              b.bottom < box.bottom,
          ),
          overlap: controls.some((a, i) =>
            controls
              .slice(i + 1)
              .some(
                (b) =>
                  a.left < b.right &&
                  a.right > b.left &&
                  a.top < b.bottom &&
                  a.bottom > b.top,
              ),
          ),
          shift: Math.abs(
            icon.top + icon.height / 2 - input.top - input.height / 2,
          ),
          delta:
            Math.max(...controls.map((c) => c.bottom)) -
            Math.min(...controls.map((c) => c.bottom)),
        };
      });
      expect(metrics.inside).toBe(true);
      expect(metrics.overlap).toBe(false);
      expect(metrics.shift).toBeLessThanOrEqual(1);
      if (w >= 1366) expect(metrics.delta).toBeLessThanOrEqual(1);
      await expect(bar).toHaveScreenshot(tab + "-" + w + ".png", {
        animations: "disabled",
        maxDiffPixelRatio: 0.001,
      });
    }
  });
}

test("SEARCH-RACE tìm lần hai trước khi kết quả lần đầu về", async ({
  page,
}) => {
  await customers(page);
  const q = page.getByLabel("Tìm khách hàng");
  let release;
  const closed = new Promise((r) => {
    release = r;
  });
  await page.route("**/api/guests?**q=M001**", async (route) => {
    const response = await route.fetch();
    await closed;
    await route.fulfill({ response });
  });
  const first = page.waitForRequest((r) => r.url().includes("q=M001"));
  await q.fill("M001");
  await q.press("Enter");
  await first;
  const done = page.waitForResponse((r) => r.url().includes("q=M001"));
  try {
    await q.fill("M002");
    await q.press("Enter");
    await expect(page.getByRole("table")).toContainText("M002");
    await expect(page.getByRole("table")).not.toContainText("M001");
  } finally {
    release();
  }
  const res = await done;
  await res.finished();
  await page.evaluate(
    () =>
      new Promise((resolve) =>
        requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
      ),
  );
  expect(await q.inputValue()).toBe("M002");
  const table = await page.getByRole("table").innerText();
  console.log("SEARCH-RACE", table.includes("M001"), table.includes("M002"));
  expect(table).toContain("M002");
});
for (const [role, shown, hidden] of [
  ["reception", ["Khách hàng", "Hóa đơn", "Dịch vụ", "Báo cáo"], ["Quản trị", "Quy định"]],
  ["admin", ["Quản trị", "Dịch vụ", "Quy định"], ["Khách hàng", "Hóa đơn", "Báo cáo"]],
  ["director", ["Quy định", "Báo cáo"], ["Quản trị", "Hóa đơn", "Dịch vụ"]],
]) {
  test("ROLE-" + role + " menu và quyền chỉnh sửa", async ({ page }) => {
    if (role === "reception") await desk(page);
    else {
      await login(page, role);
      await page.goto("/");
    }
    for (const name of shown) await expect(button(page, name)).toBeVisible();
    for (const name of hidden) await expect(button(page, name)).toHaveCount(0);
    if (role === "reception") {
      await button(page, "Khách hàng").click();
      await expect(button(page, "Sửa").first()).toBeVisible();
    } else if (role === "director") {
      await button(page, "Quy định").click();
      await expect(button(page, "Sửa").first()).toBeVisible();
    } else {
      await button(page, "Quản trị").click();
      await expect(button(page, "Tạo tài khoản")).toBeVisible();
    }
  });
}

test("EMPTY-DATE tra cứu theo ngày không cần từ khóa", async ({ page }) => {
  await customers(page, true);
  await page.getByLabel("Từ ngày").fill(date(-1));
  await page.getByLabel("Đến ngày").fill(date());
  await button(page, "Tra cứu").click();
  await expect(page.getByRole("alert")).toHaveCount(0);
});
test("NO-GUEST phân biệt khách không tồn tại với khách chưa lưu trú theo B5", async ({
  page,
}) => {
  await customers(page, true);
  await page.getByLabel("Tìm lịch sử lưu trú").fill("ZNOEXIST0001");
  await button(page, "Tra cứu").click();
  await expect(
    page.getByText("Không tìm thấy khách hàng", { exact: false }),
  ).toBeVisible({ timeout: 1500 });
});
test("TITLE-DEMO nhận biết môi trường qua tab khi health trả demo", async ({
  page,
}) => {
  await page.route("**/api/health", async (route) => {
    const res = await route.fetch();
    await route.fulfill({
      response: res,
      json: { ...(await res.json()), mode: "demo" },
    });
  });
  await desk(page);
  await expect(
    page.getByText("Hotel Desk", { exact: true }),
  ).toBeVisible();
  expect(await page.title()).toMatch(/demo/i);
});
test("INV-GROUP cơ quan chủ động trả cho hai phòng", async ({ page }) => {
  await desk(page);
  const a = await stay(page, 405),
    b = await stay(page, 406);
  const data = { stayIds: [a.id, b.id], paymentDate: date() };
  const preview = await json(post(page, "invoices/preview", data));
  const inv = await json(
    post(page, "invoices", {
      ...data,
      isOrganization: true,
      payerName: "Công ty thử nghiệm",
      payerAddress: "Hà Nội",
      expectedTotal: preview.netTotal,
    }),
  );
  const saved = await get(page, "invoices/" + inv.id);
  expect(saved.payerName).toBe("Công ty thử nghiệm");
  expect(saved.lines.map((l) => l.stayId).sort()).toEqual([a.id, b.id].sort());
  expect(saved.total).toBe(preview.netTotal);
});

test("SEARCH-RESET phân biệt hồ sơ chưa lưu trú và phục hồi bộ lọc", async ({
  page,
}) => {
  await customers(page, true);
  const recent = await get(page, "guests/history?page=1&pageSize=10");
  const search = page.getByLabel("Tìm lịch sử lưu trú");
  await search.fill("M001");
  await search.press("Enter");
  await expect(page.getByRole("table")).toContainText(
    "Không có lượt lưu trú phù hợp",
  );
  await expect(page.getByText("Không tìm thấy khách hàng")).toHaveCount(0);
  await button(page, "Xóa bộ lọc").click();
  await expect(search).toHaveValue("");
  await expect(page.getByRole("table")).toContainText(recent.items[0].stayCode);
});

for (const role of ["admin", "director"]) {
  test(
    "BOARD-" + role + " tình trạng hiện tại và kỳ chọn không lộ hồ sơ",
    async ({ page }) => {
      await login(page, role);
      const privateRequests = [];
      page.on("request", (r) => {
        if (/\/api\/(reservations|stays)(\?|$)/.test(r.url()))
          privateRequests.push(r.url());
      });
      await page.goto("/");
      await expect(button(page, "Phòng 102 · Đang thuê")).toBeVisible();
      await expect(button(page, "Phòng 103 · Đã đặt")).toBeVisible();
      await page.getByLabel("Ngày nhận").fill(date(3));
      await page.getByLabel("Ngày trả").fill(date(4));
      await expect(button(page, "Phòng 102 · Trống")).toContainText(
        "Hiện tại · Đang thuê",
      );
      await button(page, "Phòng 103 · Trống").click();
      await expect(page.getByRole("dialog")).toContainText("Đã đặt");
      await expect(page.getByRole("dialog")).not.toContainText("Phạm Bảo Ngọc");
      expect(privateRequests).toEqual([]);
    },
  );
}
test("OVERDUE phiếu quá ngày dự kiến vẫn truy cập được từ phòng", async ({
  page,
}) => {
  await page.route("**/api/stays", async (route) => {
    const response = await route.fetch();
    const stays = await response.json();
    await route.fulfill({
      response,
      json: stays.map((s) => (s.number === "102" ? { ...s, end: date() } : s)),
    });
  });
  await desk(page);
  await button(page, "Phòng 102 · Đang thuê").click();
  await page.getByRole("button", { name: /Lê Thu Hà/ }).click();
  await expect(page.getByRole("dialog")).toContainText("Đơn giá đã chốt");
});
test("RULE-FUTURE sửa phụ thu đã hẹn, giữ nguyên khi lưu lại", async ({
  page,
}) => {
  await login(page, "director");
  await page.goto("/");
  await button(page, "Quy định").click();
  await button(page, "Phụ thu").click();
  await button(page, "Thêm dòng").click();
  await page.getByLabel("Tỷ lệ dòng 1").fill("31");
  await button(page, "Xác nhận lưu phụ thu").click();
  const row = page.getByRole("row").filter({ hasText: "Sắp áp dụng" });
  await expect(row).toContainText("31%");
  await row.getByRole("button", { name: "Sửa" }).click();
  await page.getByLabel("Tỷ lệ dòng 1").fill("42");
  await button(page, "Xác nhận lưu phụ thu").click();
  await expect(row).toContainText("42%");
  await row.getByRole("button", { name: "Sửa" }).click();
  await button(page, "Xác nhận lưu phụ thu").click();
  await expect(page.getByRole("status")).toContainText("Không có thay đổi");
});
test("LIMIT-LIVE lễ tân dùng giới hạn của giám đốc cho cả hai biểu mẫu", async ({
  page,
}) => {
  await login(page, "director");
  const update = await page.request.put("/api/rules/max-guests", {
    headers: { "X-Hotel-Request": "1" },
    data: { maxGuests: 4 },
  });
  expect(update.ok()).toBeTruthy();
  await page.context().clearCookies();
  await desk(page);
  await button(page, "Phòng 101 · Trống").click();
  await button(page, "Đặt phòng").click();
  await expect(page.getByRole("dialog").getByLabel("Số khách")).toHaveAttribute(
    "max",
    "4",
  );
  await button(page, "Đóng").click();
  await button(page, "Phòng 101 · Trống").click();
  await button(page, "Nhận phòng").click();
  for (let i = 0; i < 3; i++) await button(page, "Thêm khách").click();
  await expect(page.getByRole("dialog")).toContainText("4/4");
  await button(page, "Thêm khách").click();
  await expect(page.getByRole("alert")).toContainText("Khách thứ 5");
});
