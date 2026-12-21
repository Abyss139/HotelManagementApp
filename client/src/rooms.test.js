import { expect, test } from "vitest";
import {
  guestErrors,
  conflict,
  validateGuests,
  filterRooms,
  dateAt,
} from "./rooms";

test("adjacent bookings and editing the same booking are allowed", () => {
  const stay = { id: 1, number: "101", start: "2026-12-31", end: "2027-01-02" };
  expect(conflict([stay], { ...stay })).toBeUndefined();
  expect(
    conflict([stay], { number: "101", start: "2027-01-02", end: "2027-01-03" }),
  ).toBeUndefined();
  expect(
    conflict([stay], { number: "101", start: "2027-01-01", end: "2027-01-03" }),
  ).toBe(stay);
  expect(dateAt(1, new Date("2026-12-31T01:00:00Z"))).toBe("2027-01-01");
});

test("BM2 accepts mixed guest types and flags duplicate IDs on the correct row", () => {
  const guest = {
    name: "Minh",
    type: "Nội địa",
    address: "Huế",
    document: "AB01",
    phone: "0900000000",
  };
  const other = { ...guest, type: "Nước ngoài", document: "AB02" };
  expect(validateGuests([guest, other])).toEqual([{}, {}]);
  expect(
    validateGuests([guest, { ...other, document: " ab01 " }])[1].document,
  ).toMatch(/trùng/);
});

const rooms = [
  { number: "101", type: "A", status: "available" },
  { number: "102", type: "B", status: "available" },
  { number: "201", type: "A", status: "occupied" },
];

test("combines room number, type and status", () => {
  expect(
    filterRooms(rooms, { number: " 01 ", type: "A", status: "available" }),
  ).toEqual([rooms[0]]);
});

test("cleared filters show all rooms", () => {
  expect(filterRooms(rooms, { number: "", type: "", status: "" })).toEqual(
    rooms,
  );
});

test("hotel day changes at 17:00 UTC, including year boundaries", () => {
  expect(dateAt(0, new Date("2026-12-31T16:59:59Z"))).toBe("2026-12-31");
  expect(dateAt(0, new Date("2026-12-31T17:00:00Z"))).toBe("2027-01-01");
});
test("guest contact fields are required on check-in and booking", () => {
  const guest = {
    name: "An",
    address: "Huế",
    document: "001234567890",
    phone: "+84912345678",
  };
  for (const stay of [false, true]) {
    expect(guestErrors(guest, stay)).toEqual({});
    for (const document of ["", "1", "12345678901", "AB!!123"]) {
      expect(guestErrors({ ...guest, document }, stay).document).toBeTruthy();
    }
    for (const phone of ["", "01234567", "abc", "09000000000a"]) {
      expect(guestErrors({ ...guest, phone }, stay).phone).toBeTruthy();
    }
  }
});

test("an open stay blocks a new booking even after expected departure and with identical numeric ids", () => {
  const stay = {
    number: "103",
    id: 7,
    start: dateAt(-2),
    end: dateAt(),
    checkedIn: true,
  };
  const booking = { number: "103", id: 7, start: dateAt(1), end: dateAt(2) };
  expect(conflict([stay], booking)).toBe(stay);
  expect(conflict([{ ...stay, end: dateAt(2) }], booking)).toBeDefined();
  expect(conflict([{ ...stay, end: dateAt(1) }], booking)).toBeUndefined();
});
