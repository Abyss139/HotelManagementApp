import { useEffect, useState } from "react";
import { request } from "./Access";
import { Icon } from "./Icon";
import {
  dateAt,
  dateLabel,
  filterRooms,
  money,
  roomStatus,
  statuses,
} from "./rooms";

const icons = {
  available: "door_open",
  occupied: "bed",
  reserved: "calendar_month",
  cleaning: "cleaning_services",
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

export const hide = (e) => (e.currentTarget.style.visibility = "hidden");

const tierPhotos = {
  A: ["a-1", "a-2", "a-3", "a-4"],
  B: ["b-1", "b-2", "b-3"],
  C: ["c-1", "c-2", "c-3"],
};

export function roomImage(type, number) {
  const list = tierPhotos[type] ?? tierPhotos.A;
  let idx = 0;
  if (number != null && String(number).trim() !== "") {
    const text = String(number).trim();
    const numeric = Number(text);
    if (Number.isInteger(numeric)) {
      const floor = Math.floor(numeric / 100);
      const pos = numeric % 100;
      idx = Math.abs(floor * 2 + pos) % list.length;
    } else {
      let hash = 0;
      for (let i = 0; i < text.length; i++)
        hash = (hash * 31 + text.charCodeAt(i)) >>> 0;
      idx = hash % list.length;
    }
  }
  return `/images/rooms/${list[idx]}.jpg`;
}

export function Status({ status }) {
  return (
    <span className={"status " + status}>
      <i />
      {statuses[status]}
    </span>
  );
}

function RoomCard({ room, open, period }) {
  return (
    <article>
      <button
        className={"card " + room.status}
        onClick={() => open(room)}
        aria-label={"Phòng " + room.number + " · " + statuses[room.status]}
      >
        <span className="cardMedia">
          <img
            src={roomImage(room.type, room.number)}
            alt=""
            loading="lazy"
            onError={hide}
          />
          <Status status={room.status} />
        </span>
        <span className="cardBody">
          <span className="cardHead">
            <strong>{room.number}</strong>
            <Icon name={icons[room.status]} />
          </span>
          {period && <small>Hiện tại · {statuses[room.now]}</small>}
          <span className="priceLine">
            <span>Loại {room.type}</span>
            <span>
              {money.format(room.price)}
              <em>/ngày</em>
            </span>
          </span>
        </span>
      </button>
    </article>
  );
}

export function Board({ demo, rooms, schedule, today, openRoom }) {
  const [filters, set] = useState(initial);
  const [table, setTable] = useState(false);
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
  // Only the offline demo has its entire schedule locally. Limited roles use the same room API.
  const path =
    !demo && period && !invalidDate
      ? "rooms?start=" + range.start + "&end=" + range.end
      : "";
  const [result, setResult] = useState(null);
  useEffect(() => {
    if (!path) return;
    let active = true;
    request(path)
      .then((items) => {
        if (active) setResult({ path, rooms, items });
      })
      .catch(() => {
        if (active)
          setResult({
            path,
            rooms,
            error: "Không tải được lịch phòng. Hãy chọn lại khoảng ngày.",
          });
      });
    return () => {
      active = false;
    };
  }, [path, rooms]);
  const match = result?.path === path && result.rooms === rooms ? result : null;
  const decorated = demo
    ? rooms.map((room) => ({
        ...room,
        now: roomStatus(room, schedule, today, dateAt(1)),
        status: roomStatus(room, schedule, range.start, range.end),
      }))
    : path
      ? (match?.items ?? [])
      : rooms;
  const filtered = filterRooms(decorated, filters);
  const floors = Object.groupBy(filtered, (room) =>
    Math.floor(Number(room.number) / 100),
  );
  const types = [...new Set(rooms.map((r) => r.type))].sort();
  const open = (room) => openRoom(room, range);
  const error = invalidDate
    ? "Chọn ngày nhận từ hôm nay và ngày trả sau ngày nhận."
    : invalidPrice
      ? "Giá không được âm và giá đến phải lớn hơn hoặc bằng giá từ."
      : (match?.error ?? "");
  const count = (status) =>
    (demo ? decorated : rooms).filter((r) => r.now === status).length;
  const occupancy = rooms.length
    ? Math.round((count("occupied") / rooms.length) * 100)
    : 0;
  const stats = [
    ["available", "Phòng trống", count("available"), icons.available],
    ["occupied", "Đang có khách", count("occupied"), icons.occupied],
    ["reserved", "Đặt trước hôm nay", count("reserved"), icons.reserved],
    ["rate", "Công suất phòng", occupancy + "%", "speed"],
  ];

  return (
    <>
      <section className="hero">
        <p className="eyebrow">Hôm nay · {dateLabel(today)}</p>
        <h1>Sơ đồ phòng</h1>
        <p>
          {period && !invalidDate
            ? "Lịch trống từ " +
              dateLabel(range.start) +
              " đến " +
              dateLabel(range.end)
            : "Tìm phòng phù hợp và nhận khách chỉ trong vài bước"}{" "}
          · {rooms.length} phòng
        </p>
      </section>

      <div className="searchCard">
        <label className="searchField">
          <span>Số phòng</span>
          <span className="withIcon">
            <Icon name="search" />
            <input
              placeholder="Ví dụ: 101"
              aria-label="Số phòng"
              {...field("number")}
            />
          </span>
        </label>
        <label className="searchField">
          <span>Loại phòng</span>
          <select aria-label="Loại phòng" {...field("type")}>
            <option value="">Tất cả loại</option>
            {types.map((type) => (
              <option key={type} value={type}>
                Loại {type}
              </option>
            ))}
          </select>
        </label>
        <label className="searchField">
          <span>Ngày nhận</span>
          <input type="date" min={today} {...field("start")} />
        </label>
        <label className="searchField">
          <span>Ngày trả</span>
          <input type="date" min={filters.start || today} {...field("end")} />
        </label>
        <label className="searchField">
          <span>Giá từ (đ)</span>
          <input type="number" min="0" placeholder="0" {...field("minPrice")} />
        </label>
        <label className="searchField">
          <span>Giá đến (đ)</span>
          <input
            type="number"
            min="0"
            placeholder="Không giới hạn"
            {...field("maxPrice")}
          />
        </label>
        <button className="btn reset" onClick={() => set(initial)}>
          <Icon name="restart_alt" />
          Đặt lại
        </button>
      </div>

      <div className="stats">
        {stats.map(([key, label, value, icon]) => (
          <div key={key} className={"stat " + key}>
            <span className="statIcon">
              <Icon name={icon} />
            </span>
            <span>
              <small>{label}</small>
              <strong>{value}</strong>
            </span>
          </div>
        ))}
      </div>

      <div className="toolbar">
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
        <div className="switch">
          <button
            aria-label="Thẻ phòng"
            aria-pressed={!table}
            onClick={() => setTable(false)}
          >
            <Icon name="grid_view" filled={!table} />
            Thẻ phòng
          </button>
          <button
            aria-label="Danh sách"
            aria-pressed={table}
            onClick={() => setTable(true)}
          >
            <Icon name="table_rows" filled={table} />
            Danh sách
          </button>
        </div>
      </div>

      {error ? (
        <p className="empty error" role="alert">
          {error}
        </p>
      ) : path && !match ? (
        <p className="empty" role="status">
          Đang tải lịch phòng…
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
                    <span className="roomCell">
                      <img
                        src={roomImage(room.type, room.number)}
                        alt=""
                        loading="lazy"
                        onError={hide}
                      />
                      <strong>{room.number}</strong>
                    </span>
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
                      <Icon name="chevron_right" />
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
              <Icon name="apartment" />
              Tầng {floor}
              <small>{list.length} phòng</small>
              <span />
            </h2>
            <div className="roomGrid">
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
