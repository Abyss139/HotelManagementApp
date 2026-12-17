export function filterRooms(rooms, { number, type, status }) {
  return rooms.filter(
    (room) =>
      room.number.includes(number.trim()) &&
      (!type || room.type === type) &&
      (!status || room.status === status),
  );
}
