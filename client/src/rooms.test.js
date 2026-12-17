import { expect, test } from "vitest";
import { filterRooms } from "./rooms";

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
