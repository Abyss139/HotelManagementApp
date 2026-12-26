export function groupUsages(rows) {
  const groups = new Map();
  for (const row of rows) {
    const key = JSON.stringify([
      row.stayId,
      row.serviceId,
      row.unit,
      row.unitPrice,
    ]);
    if (!groups.has(key))
      groups.set(key, { ...row, key, quantity: 0, amount: 0, items: [] });
    const group = groups.get(key);
    group.items.push(row);
    group.quantity += row.quantity;
    group.amount += row.amount;
  }
  return [...groups.values()];
}
const percent = new Intl.NumberFormat("vi-VN", {
  style: "percent",
  maximumFractionDigits: 2,
});

export function formatRevenueShare(amount, total) {
  return percent.format(total === 0 ? 0 : amount / total);
}
