export const statuses = {
  available: "Trống",
  occupied: "Đang thuê",
  reserved: "Đã đặt",
  cleaning: "Đang dọn dẹp",
};
export const money = new Intl.NumberFormat("vi-VN", {
  style: "currency",
  currency: "VND",
});
export const dateLabel = (date) => date.split("-").reverse().join("/");
export const hotelTimeZone = "Asia/Ho_Chi_Minh";
const hotelDate = new Intl.DateTimeFormat("sv-SE", {
  timeZone: hotelTimeZone,
  year: "numeric",
  month: "2-digit",
  day: "2-digit",
});
export function dateAt(offset = 0, now = new Date()) {
  const day = hotelDate.format(now);
  if (offset === 0) return day;
  const date = new Date(day + "T00:00:00Z");
  date.setUTCDate(date.getUTCDate() + offset);
  return date.toISOString().slice(0, 10);
}

export const emptyGuest = {
  name: "",
  document: "",
  phone: "",
  address: "",
  type: "Nội địa",
};
export const demoGuests = [
  ["Nguyễn Minh Anh", "M001", "Đà Nẵng"],
  ["Trần Gia Huy", "M002", "TP. Hồ Chí Minh"],
  ["Lê Thu Hà", "M003", "Hà Nội"],
  ["Phạm Bảo Ngọc", "M004", "Cần Thơ"],
  ["Vũ Nhật Nam", "M005", "Huế"],
  ["Đỗ Hoài An", "M006", "Đà Lạt"],
].map(([name, document, address], index) => ({
  ...emptyGuest,
  name,
  document,
  address,
  customerId: "KH" + (index + 1),
  phone: "090000000" + index,
}));

// Use local calendar days so the demo also works around midnight in Vietnam.
export function sampleSchedule(rooms) {
  return rooms
    .filter((room) => ["occupied", "reserved"].includes(room.status))
    .map((room, i) => {
      const checkedIn = room.status === "occupied";
      const guest = demoGuests[i % demoGuests.length];
      return {
        id: i + 1,
        number: room.number,
        guest,
        count: 1,
        deposit: 0,
        note: "",
        customerId: guest.customerId,
        ...(checkedIn ? { guests: [guest], price: room.price } : {}),
        start: dateAt(checkedIn ? -1 : 0),
        end: dateAt(1 + (i % 3)),
        created: dateAt(-1),
        checkedIn,
      };
    });
}

export function customerNumber(guest, schedule) {
  const documents = [
    ...demoGuests,
    ...schedule.map((item) => item.reservation?.guest ?? item.guest),
  ];
  const match = documents.find(
    (person) =>
      person.document.trim().toUpperCase() ===
      guest.document.trim().toUpperCase(),
  );
  return match?.customerId ?? "KH" + (documents.length + 1);
}

export function conflict(schedule, booking) {
  return schedule.find(
    (item) =>
      item.number === booking.number &&
      (item.checkedIn || item.id !== booking.id) &&
      (!item.end ||
        (item.checkedIn && item.end <= dateAt()) ||
        booking.start < item.end) &&
      (!booking.end || booking.end > item.start),
  );
}

export function roomStatus(room, schedule, start, end) {
  const current = conflict(schedule, { number: room.number, start, end });
  if (current) return current.checkedIn ? "occupied" : "reserved";
  if (room.status === "cleaning" && start === dateAt()) return "cleaning";
  return "available";
}

export function filterRooms(
  rooms,
  { number, type, status, minPrice, maxPrice },
) {
  return rooms.filter(
    (room) =>
      room.number.includes(number.trim()) &&
      (!type || room.type === type) &&
      (!status || room.status === status) &&
      (!minPrice || room.price >= Number(minPrice)) &&
      (!maxPrice || room.price <= Number(maxPrice)),
  );
}

export function guestErrors(guest, requireAddress = false) {
  const errors = {};
  if (!guest.name.trim()) errors.name = "Nhập họ tên khách.";
  const doc = guest.document?.trim();
  const phone = guest.phone?.trim();
  if (!doc) errors.document = "Nhập CCCD hoặc hộ chiếu.";
  else if (
    !/^(?:[0-9]{12}|(?=[A-Za-z0-9]*[A-Za-z])(?=[A-Za-z0-9]*[0-9])[A-Za-z0-9]{4,20})$/.test(
      doc,
    )
  )
    errors.document =
      "CCCD cần 12 chữ số hoặc hộ chiếu gồm 4–20 ký tự có cả chữ và số.";
  if (!phone) errors.phone = "Nhập số điện thoại.";
  else if (
    !/^(?:0[1-9][0-9]{8,9}|\+84[1-9][0-9]{8,9}|\+(?!84)[1-9][0-9]{7,13})$/.test(
      phone,
    )
  )
    errors.phone =
      "Nhập số điện thoại bắt đầu bằng 0 (10–11 chữ số) hoặc mã quốc tế có dấu +.";
  if (requireAddress && !guest.address.trim())
    errors.address = "Nhập địa chỉ của khách.";
  return errors;
}

export function validateGuests(guests) {
  const seen = new Set();
  return guests.map((guest) => {
    const errors = guestErrors(guest, true);
    const key = guest.document.trim().toUpperCase();
    if (key && seen.has(key))
      errors.document = "Giấy tờ trùng với khách phía trên.";
    seen.add(key);
    return errors;
  });
}

export function validatePeriod(booking, schedule, room, stay = false) {
  if (!booking.start) return "Nhập ngày bắt đầu.";
  if (stay && booking.start > dateAt()) return "Chưa đến ngày nhận phòng.";
  if (!stay && booking.start < dateAt()) return "Ngày nhận phải từ hôm nay.";
  if (stay && booking.end && booking.end <= dateAt())
    return "Ngày trả dự kiến phải sau hôm nay.";
  if ((!stay || booking.end) && booking.end <= booking.start)
    return "Ngày trả phải sau ngày nhận.";
  if (booking.start === dateAt() && room.status === "cleaning")
    return "Phòng đang dọn dẹp hôm nay.";
  const overlap = conflict(schedule, booking);
  if (overlap)
    return (
      "Trùng lịch phòng " +
      room.number +
      " từ " +
      dateLabel(overlap.start) +
      (overlap.end ? " đến " + dateLabel(overlap.end) : " (đang thuê)") +
      "."
    );
  return "";
}
