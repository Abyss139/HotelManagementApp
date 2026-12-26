import { expect, test } from "vitest";
import { groupUsages } from "./usage";
test("Cộng số lượng nhưng giữ từng lượt, tách giá và phòng", () => {
  const row = {
    stayId: 1,
    serviceId: 1,
    unit: "chai",
    unitPrice: 10000,
    quantity: 1,
    amount: 10000,
  };
  const groups = groupUsages([
    row,
    { ...row, quantity: 9, amount: 90000 },
    { ...row, stayId: 2 },
    { ...row, unitPrice: 12000, amount: 12000 },
  ]);
  expect(groups).toHaveLength(3);
  expect(groups[0]).toMatchObject({ amount: 100000, quantity: 10 });
  expect(groups[0].items).toHaveLength(2);
  expect(row.quantity).toBe(1);
});
