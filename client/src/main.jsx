import { createRoot } from "react-dom/client";
import { useEffect, useState } from "react";
import { BedDouble, Building2, RotateCcw, Search } from "lucide-react";
import { filterRooms } from "./rooms";
import "./index.css";

const statuses = {
  available: {
    label: "Trống",
    colors: "bg-emerald-50 text-emerald-800",
    dot: "bg-emerald-500",
  },
  occupied: {
    label: "Đang thuê",
    colors: "bg-blue-50 text-blue-800",
    dot: "bg-blue-500",
  },
  reserved: {
    label: "Đã đặt",
    colors: "bg-amber-50 text-amber-900",
    dot: "bg-amber-500",
  },
  cleaning: {
    label: "Đang dọn dẹp",
    colors: "bg-slate-100 text-slate-700",
    dot: "bg-slate-400",
  },
};
const money = new Intl.NumberFormat("vi-VN", {
  style: "currency",
  currency: "VND",
});
const initialFilters = { number: "", type: "", status: "" };

function RoomCard({ room }) {
  const status = statuses[room.status];
  return (
    <article className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
      <div className="flex items-center justify-between gap-2">
        <h3 className="text-2xl font-bold">{room.number}</h3>
        <span
          className={`rounded-md px-2 py-1 text-xs font-semibold ${status.colors}`}
        >
          {status.label}
        </span>
      </div>
      <div className="mt-4 flex flex-wrap items-center gap-1.5 text-sm text-slate-600">
        <BedDouble size={17} aria-hidden="true" /> Loại {room.type}
        <span className="ml-auto">{money.format(room.price)}/ngày</span>
      </div>
    </article>
  );
}

function RoomBoard({ rooms }) {
  const [filters, setFilters] = useState(initialFilters);
  const visible = filterRooms(rooms, filters);
  const floors = Object.groupBy(visible, (room) =>
    Math.floor(Number(room.number) / 100),
  );
  const types = [...new Set(rooms.map((room) => room.type))].sort();
  return (
    <main className="mx-auto max-w-7xl px-5 py-8">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="mr-auto text-3xl font-bold tracking-tight">
          Sơ đồ phòng
        </h1>
        <label className="flex items-center gap-2 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm">
          <Search size={17} aria-hidden="true" />
          <input
            aria-label="Số phòng"
            placeholder="Tìm số phòng"
            value={filters.number}
            onChange={(e) => setFilters({ ...filters, number: e.target.value })}
          />
        </label>
        <select
          aria-label="Loại phòng"
          className="rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm"
          value={filters.type}
          onChange={(e) => setFilters({ ...filters, type: e.target.value })}
        >
          <option value="">Tất cả loại phòng</option>
          {types.map((type) => (
            <option key={type} value={type}>
              Loại {type}
            </option>
          ))}
        </select>
      </div>
      <div className="mt-6 flex flex-wrap items-center gap-2 border-b border-slate-200 pb-5">
        {Object.entries({ "": { label: "Tất cả" }, ...statuses }).map(
          ([key, status]) => (
            <button
              key={key}
              aria-pressed={filters.status === key}
              onClick={() => setFilters({ ...filters, status: key })}
              className="flex items-center gap-2 rounded-full border border-slate-200 bg-white px-4 py-2 text-sm font-medium aria-pressed:border-teal-900 aria-pressed:bg-teal-900 aria-pressed:text-white"
            >
              {key && <span className={`size-2 rounded-full ${status.dot}`} />}
              {status.label}
              <span className="opacity-75">
                {filterRooms(rooms, { ...filters, status: key }).length}
              </span>
            </button>
          ),
        )}
        <button
          className="ml-auto flex items-center gap-2 p-2 text-sm text-teal-800"
          onClick={() => setFilters(initialFilters)}
        >
          <RotateCcw size={15} /> Đặt lại
        </button>
      </div>
      {visible.length === 0 && (
        <p role="status" className="py-16 text-center">
          Không tìm thấy phòng phù hợp.
        </p>
      )}
      {Object.entries(floors).map(([floor, list]) => (
        <section key={floor} className="mt-6">
          <h2 className="mb-3 text-lg font-semibold">Tầng {floor}</h2>
          <div className="grid gap-3 sm:grid-cols-2 md:grid-cols-3 xl:grid-cols-6">
            {list.map((room) => (
              <RoomCard key={room.number} room={room} />
            ))}
          </div>
        </section>
      ))}
    </main>
  );
}

function App() {
  const [rooms, setRooms] = useState(null);
  const [failed, setFailed] = useState(false);
  useEffect(() => {
    fetch("/api/rooms")
      .then((response) => {
        if (!response.ok) throw new Error("Room list unavailable");
        return response.json();
      })
      .then(setRooms)
      .catch(() => setFailed(true));
  }, []);
  return (
    <>
      <header className="bg-teal-950 text-white">
        <div className="mx-auto flex max-w-7xl items-center gap-3 px-5 py-4">
          <Building2 size={25} aria-hidden="true" />
          <span className="text-xl font-semibold">Hotel Desk</span>
          <span className="ml-auto text-sm text-teal-100">Dữ liệu mẫu</span>
        </div>
      </header>
      {failed ? (
        <p role="alert" className="p-8 text-center">
          Chưa tải được danh sách phòng.{" "}
          <button className="underline" onClick={() => location.reload()}>
            Thử lại
          </button>
        </p>
      ) : rooms ? (
        <RoomBoard rooms={rooms} />
      ) : (
        <p className="p-8 text-center">Đang tải phòng…</p>
      )}
    </>
  );
}

createRoot(document.getElementById("root")).render(<App />);
