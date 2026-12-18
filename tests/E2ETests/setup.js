import { request, expect } from "@playwright/test";
import { randomUUID } from "node:crypto";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";

function dayOffset(offset) {
  const now = new Date();
  const date = new Date(
    Date.UTC(now.getFullYear(), now.getMonth(), now.getDate() + offset),
  );
  return date.toISOString().slice(0, 10);
}

export default async function setup(config) {
  if (!process.env.E2E_BOOTSTRAP) return;
  const api = await request.newContext({
    baseURL: config.projects[0].use.baseURL,
    extraHTTPHeaders: { "X-Hotel-Request": "1" },
  });
  const post = async (path, data) => {
    const result = await api.post("/api/" + path, { data });
    expect(result.ok(), path + " " + result.status()).toBeTruthy();
    return result;
  };
  const password = randomUUID();
  const temporary = randomUUID();
  const login = (username, pwd) => post("session", { username, password: pwd });
  const change = (current) => post("session/password", { current, password });

  await login("admin", process.env.E2E_BOOTSTRAP);
  expect((await api.get("/api/rooms")).status()).toBe(403);
  await change(process.env.E2E_BOOTSTRAP);
  await login("admin", password);
  await post("access/accounts", {
    username: "reception",
    name: "Lễ tân",
    password: temporary,
    roles: [3],
  });
  await post("access/accounts", {
    username: "director",
    name: "Giám đốc",
    password: temporary,
    roles: [2],
  });

  if (process.env.HOTEL_ACCEPTANCE === "1") {
    await login("reception", temporary);
    await change(temporary);
    await api.dispose();
    process.env.E2E_PASSWORD = password;
    return;
  }

  // Director activates password and seeds the 24 baseline rooms via BM1 batch API
  await login("director", temporary);
  await change(temporary);
  await login("director", password);

  const typeMap = { A: 1, B: 2, C: 3 };
  const sampleRooms = JSON.parse(
    readFileSync(
      resolve(process.cwd(), "../../src/HotelManagementApp.DAL/Data/rooms.json"),
      "utf8",
    ),
  );
  const createdResp = await post(
    "rooms/batch",
    sampleRooms.map((r) => ({
      number: r.number,
      roomTypeId: typeMap[r.type],
      note: null,
    })),
  );
  const createdRooms = await createdResp.json();
  const roomByNumber = Object.fromEntries(
    createdRooms.map((r) => [r.number, r]),
  );

  // Reception activates password, seeds baseline guests & initial occupancy for 102 and 103
  await login("reception", temporary);
  await change(temporary);
  await login("reception", password);

  const sampleGuests = [
    ["Nguyễn Minh Anh", "M001", "0900000000", "Đà Nẵng"],
    ["Trần Gia Huy", "M002", "0900000001", "TP. Hồ Chí Minh"],
    ["Lê Thu Hà", "M003", "0900000002", "Hà Nội"],
    ["Phạm Bảo Ngọc", "M004", "0900000003", "Cần Thơ"],
  ];
  for (const [name, document, phone, address] of sampleGuests) {
    await post("guests", { name, guestTypeId: 1, document, phone, address });
  }

  // Room 102 occupied today..+2, Room 103 reserved today..+2
  await post("stays", {
    roomId: roomByNumber["102"].id,
    start: dayOffset(-1),
    end: dayOffset(2),
    reservationId: null,
    guests: [
      {
        name: "Lê Thu Hà",
        guestTypeId: 1,
        document: "M003",
        phone: "0900000002",
        address: "Hà Nội",
      },
    ],
  });
  await post("reservations", {
    roomId: roomByNumber["103"].id,
    start: dayOffset(0),
    end: dayOffset(2),
    count: 1,
    deposit: 0,
    note: "Đặt mẫu",
    guest: {
      name: "Phạm Bảo Ngọc",
      document: "M004",
      phone: "0900000003",
      guestTypeId: 1,
      address: "Cần Thơ",
    },
  });

  // Reuse the seeded reception session for room-only flows, without persisting cookies.
  process.env.E2E_RECEPTION_COOKIES = JSON.stringify((await api.storageState()).cookies);
  await api.dispose();
  process.env.E2E_PASSWORD = password;
}
