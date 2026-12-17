import { expect, test } from "vitest";
import { conflict, validateGuests, filterRooms, dateAt } from "./rooms";

test("adjacent bookings and editing the same booking are allowed", () => {
  const stay = { id: 1, number: "101", start: "2026-12-31", end: "2027-01-02" };
  expect(conflict([stay], { ...stay })).toBeUndefined();
  expect(
    conflict([stay], { number: "101", start: "2027-01-02", end: "2027-01-03" }),
  ).toBeUndefined();
  expect(
    conflict([stay], { number: "101", start: "2027-01-01", end: "2027-01-03" }),
  ).toBe(stay);
  expect(dateAt(1, new Date(2026, 11, 31))).toBe("2027-01-01");
});

test("BM2 accepts mixed guest types and flags duplicate IDs on the correct row", () => {
  const guest = {
    name: "Minh",
    type: "Nội địa",
    address: "Huế",
    document: "AB01",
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
