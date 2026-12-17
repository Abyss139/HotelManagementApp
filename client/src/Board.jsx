import { useState } from "react";
import {
  Search,
  LayoutGrid,
  Rows3,
  RotateCcw,
  ChevronRight,
  SlidersHorizontal,
  CalendarDays,
  DoorOpen,
  BedDouble,
  Brush,
  Building2,
} from "lucide-react";
import {
  dateAt,
  dateLabel,
  filterRooms,
  money,
  roomStatus,
  statuses,
} from "./rooms";

const icons = {
  available: DoorOpen,
  occupied: BedDouble,
  reserved: CalendarDays,
  cleaning: Brush,
};
const initial = {
  number: "",
  type: "",
  status: "",
  minPrice: "",
  maxPrice: "",
  start: "",
  end: "",
};

export function Status({ status }) {
  return (
    <span className={"status " + status}>
      <i />
      {statuses[status]}
    </span>
  );
}

function RoomCard({ room, open, period }) {
  const Icon = icons[room.status];
  return (
    <article>
      <button
        className={"card " + room.status}
        onClick={() => open(room)}
        aria-label={"Phòng " + room.number + " · " + statuses[room.status]}
      >
        <span className="cardHead">
          <strong>{room.number}</strong>
          <Icon size={21} />
        </span>
        <Status status={room.status} />
        {period && <small>Hiện tại · {statuses[room.now]}</small>}
        <span className="priceLine">
          <span>Loại {room.type}</span>
          <span>{money.format(room.price)}</span>
        </span>
      </button>
    </article>
  );
}

export function Board({ rooms, schedule, today, openRoom }) {
  const [filters, set] = useState(initial);
  const [table, setTable] = useState(false);
  const [more, setMore] = useState(false);
  function field(name) {
    return {
      value: filters[name],
      onChange: (e) => set({ ...filters, [name]: e.target.value }),
    };
  }
  const period = !!(filters.start || filters.end);
  const invalidDate =
    period &&
    (!filters.start ||
      !filters.end ||
      filters.start < today ||
      filters.end <= filters.start);
  const invalidPrice =
    Number(filters.minPrice) < 0 ||
    (filters.maxPrice !== "" &&
      Number(filters.maxPrice) < Number(filters.minPrice));
  const range = {
    start: filters.start || today,
    end: filters.end || dateAt(1),
  };
  const decorated = rooms.map((room) => ({
    ...room,
    now: roomStatus(room, schedule, today, dateAt(1)),
    status: roomStatus(room, schedule, range.start, range.end),
  }));
  const filtered = filterRooms(decorated, filters);
  const floors = Object.groupBy(filtered, (room) =>
    Math.floor(Number(room.number) / 100),
  );
  const types = [...new Set(rooms.map((r) => r.type))].sort();
  const open = (room) =>
    openRoom(
      rooms.find((item) => item.number === room.number),
      range,
    );
  const error = invalidDate
    ? "Chọn ngày nhận từ hôm nay và ngày trả sau ngày nhận."
    : invalidPrice
      ? "Giá phải từ 0 đ và giá đến phải lớn hơn hoặc bằng giá từ."
      : "";
  return (
    <>
      <div className="pageTitle">
        <div>
          <h1>Sơ đồ phòng</h1>
          <p>
            {period && !invalidDate
              ? dateLabel(range.start) + " – " + dateLabel(range.end)
              : "Hôm nay, " + dateLabel(today)}{" "}
            · {rooms.length} phòng
          </p>
        </div>
        <div className="switch">
          <button
            aria-label="Thẻ phòng"
            aria-pressed={!table}
            onClick={() => setTable(false)}
          >
            <LayoutGrid />
            Thẻ phòng
          </button>
          <button
            aria-label="Danh sách"
            aria-pressed={table}
            onClick={() => setTable(true)}
          >
            <Rows3 />
            Danh sách
          </button>
        </div>
      </div>
      <div className="tools">
        <div className="bar">
          <label className="search">
            <Search />
            <input
              placeholder="Tìm số phòng"
              aria-label="Số phòng"
              {...field("number")}
            />
          </label>
          <select aria-label="Loại phòng" {...field("type")}>
            <option value="">Tất cả loại phòng</option>
            {types.map((type) => (
              <option key={type} value={type}>
                Loại {type}
              </option>
            ))}
          </select>
          <button
            className="btn"
            aria-expanded={more}
            onClick={() => setMore(!more)}
          >
            <SlidersHorizontal />
            Ngày và giá{" "}
            {period || filters.minPrice || filters.maxPrice ? "•" : ""}
          </button>
          <button className="link reset" onClick={() => set(initial)}>
            <RotateCcw />
            Đặt lại
          </button>
        </div>
        {more && (
          <div className="more">
            <label>
              Ngày nhận
              <input type="date" min={today} {...field("start")} />
            </label>
            <label>
              Ngày trả
              <input
                type="date"
                min={filters.start || today}
                {...field("end")}
              />
            </label>
            <label>
              Giá từ (đ)
              <input
                type="number"
                min="0"
                placeholder="0"
                {...field("minPrice")}
              />
            </label>
            <label>
              Giá đến (đ)
              <input
                type="number"
                min="0"
                placeholder="Không giới hạn"
                {...field("maxPrice")}
              />
            </label>
          </div>
        )}
        <div className="tabs">
          {Object.entries({ "": "Tất cả", ...statuses }).map(
            ([status, label]) => (
              <button
                key={status}
                className={status}
                aria-pressed={filters.status === status}
                onClick={() => set({ ...filters, status })}
              >
                {status && <i />}
                {label}
                <span>
                  {error
                    ? "–"
                    : filterRooms(decorated, { ...filters, status }).length}
                </span>
              </button>
            ),
          )}
        </div>
      </div>
      {error ? (
        <p className="empty error" role="alert">
          {error}
        </p>
      ) : filtered.length === 0 ? (
        <p className="empty" role="status">
          Không tìm thấy phòng phù hợp.
        </p>
      ) : table ? (
        <div className="tableWrap">
          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Phòng</th>
                <th>Loại phòng</th>
                <th>Đơn giá/ngày</th>
                <th>Hiện tại</th>
                {period && <th>Trong kỳ chọn</th>}
                <th></th>
              </tr>
            </thead>
            <tbody>
              {filtered.map((room, i) => (
                <tr key={room.number}>
                  <td>{i + 1}</td>
                  <td>
                    <strong>{room.number}</strong>
                  </td>
                  <td>Loại {room.type}</td>
                  <td>{money.format(room.price)}</td>
                  <td>
                    <Status status={room.now} />
                  </td>
                  {period && (
                    <td>
                      <Status status={room.status} />
                    </td>
                  )}
                  <td>
                    <button className="link" onClick={() => open(room)}>
                      Chi tiết
                      <ChevronRight />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        Object.entries(floors).map(([floor, list]) => (
          <section key={floor}>
            <h2 className="floor">
              <Building2 />
              Tầng {floor}
              <span />
            </h2>
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
              {list.map((room) => (
                <RoomCard
                  key={room.number}
                  room={room}
                  open={open}
                  period={period}
                />
              ))}
            </div>
          </section>
        ))
      )}
    </>
  );
}
