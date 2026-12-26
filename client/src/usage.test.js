import { expect, test } from "vitest";
import { formatRevenueShare, groupUsages } from "./usage";

test("BM11 tính tỷ lệ theo doanh thu dịch vụ trong kỳ", () => {
  expect(formatRevenueShare(180000, 455000)).toBe("39,56%");
  expect(formatRevenueShare(25000, 455000)).toBe("5,49%");
  expect(formatRevenueShare(250000, 455000)).toBe("54,95%");
  expect(formatRevenueShare(60000, 60000)).toBe("100%");
  expect(formatRevenueShare(0, 0)).toBe("0%");
});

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
