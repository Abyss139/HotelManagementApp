import { createRoot } from "react-dom/client";
import { useEffect, useRef, useState } from "react";
import {
  Printer,
  CalendarDays,
  ClipboardList,
  LayoutGrid,
  X,
  Plus,
  Pencil,
  KeyRound,
  ChevronRight,
  ConciergeBell,
} from "lucide-react";
import {
  dateAt,
  dateLabel,
  emptyGuest,
  customerNumber,
  money,
  roomStatus,
  sampleSchedule,
} from "./rooms";
import { BookingForm, CheckInForm, Summary } from "./Forms";
import { Board, Status } from "./Board";
import "./index.css";

function Panel({ title, room, close, children }) {
  const ref = useRef(null);
  useEffect(() => {
    const modal = ref.current;
    modal.showModal();
    return () => modal.close();
  }, []);
  useEffect(() => {
    ref.current.scrollTop = 0;
  }, [title]);
  return (
    <dialog ref={ref} aria-labelledby="panel-title" onCancel={close}>
      <header className="panel-title">
        <div>
          <h2 id="panel-title">{title}</h2>
          {room && (
            <p>
              Phòng {room.number} · Loại {room.type} ·{" "}
              {money.format(room.price)}/ngày
            </p>
          )}
        </div>
        <button className="icon" onClick={close} aria-label="Đóng">
          <X />
        </button>
      </header>
      <div className="panel-content">{children}</div>
    </dialog>
  );
}

function StayReceipt({ stay, close }) {
  return (
    <>
      <Status status="occupied" />
      <dl className="summary">
        <dt>Ngày bắt đầu thuê</dt>
        <dd>{dateLabel(stay.start)}</dd>
        <dt>Đơn giá đã chốt</dt>
        <dd>{money.format(stay.price)}</dd>
        {stay.reservation && (
          <>
            <dt>Phiếu đặt</dt>
            <dd>#{stay.reservation.id}</dd>
          </>
        )}
      </dl>
      <h3>Danh sách khách lưu trú</h3>
      {stay.guests.map((guest, i) => (
        <section key={guest.document} className="receipt">
          <strong>
            {i + 1}. {guest.name}
          </strong>{" "}
          · {guest.type}
          <p>CCCD / Hộ chiếu · {guest.document}</p>
          <p>Địa chỉ · {guest.address}</p>
        </section>
      ))}
      <footer>
        <button className="btn" onClick={() => window.print()}>
          <Printer />
          In phiếu
        </button>
        <button className="btn primary" onClick={close}>
          Hoàn tất
        </button>
      </footer>
    </>
  );
}

function Desk({ rooms }) {
  const [schedule, setSchedule] = useState(() => sampleSchedule(rooms));
  const [view, setView] = useState("rooms");
  const [panel, setPanel] = useState(null);

  const [today, setToday] = useState(() => dateAt());
  useEffect(() => {
    const timer = setInterval(() => setToday(dateAt()), 30000);
    return () => clearInterval(timer);
  }, []);

  function openRoom(room, range) {
    setPanel({ room, range, step: "room" });
  }
  function showBooking(booking) {
    setPanel({
      room: rooms.find((r) => r.number === booking.number),
      step: "detail",
      booking,
    });
  }
  const room = panel?.room;
  const booking = panel?.booking;
  function close() {
    setPanel(null);
  }
  function back() {
    setPanel({ ...panel, step: booking ? "detail" : "room" });
  }
  function save(draft) {
    const id = draft.id ?? schedule.length + 1;
    const customerId = customerNumber(draft.guest, schedule);
    const record = {
      ...draft,
      id,
      customerId,
      guest: { ...draft.guest, customerId },
      created: draft.created ?? today,
    };
    setSchedule(
      draft.id
        ? schedule.map((item) => (item.id === draft.id ? record : item))
        : [...schedule, record],
    );
    showBooking(record);
  }
  const initial = booking ?? {
    ...panel?.range,
    number: room?.number,
    count: 1,
    guest: emptyGuest,
    deposit: 0,
    note: "",
    checkedIn: false,
  };
  const details = room
    ? schedule
        .filter((r) => r.number === room.number && (!r.end || r.end > today))
        .sort((a, b) => a.start.localeCompare(b.start))
    : [];
  const roomToday = room && roomStatus(room, schedule, today, dateAt(1));
  const titles = {
    room: "Chi tiết phòng",
    book: booking ? "Sửa phiếu đặt" : "Đặt phòng",
    checkin: "Nhận phòng",
    detail: booking?.checkedIn
      ? "Phiếu thuê PT" + booking.id
      : "Phiếu đặt #" + booking?.id,
  };
  const reservations = schedule
    .flatMap((item) =>
      item.checkedIn
        ? item.reservation
          ? [{ ...item.reservation, received: true }]
          : []
        : [item],
    )
    .sort((a, b) => b.id - a.id);
  return (
    <>
      <header className="masthead">
        <div className="wrap topbar">
          <div className="brand">
            <ConciergeBell size={27} />
            Hotel Desk
          </div>
          <nav>
            <button
              aria-current={view === "rooms" ? "page" : undefined}
              onClick={() => setView("rooms")}
            >
              <LayoutGrid />
              Sơ đồ phòng
            </button>
            <button
              aria-current={view === "bookings" ? "page" : undefined}
              onClick={() => setView("bookings")}
            >
              <ClipboardList />
              Phiếu đặt
            </button>
          </nav>
          <div className="profile">
            <span>LT</span>
            <div>
              Lễ tân<small>Dữ liệu mẫu</small>
            </div>
          </div>
        </div>
      </header>
      <main className="wrap">
        <div hidden={view !== "rooms"}>
          <Board
            rooms={rooms}
            today={today}
            schedule={schedule}
            openRoom={openRoom}
          />
        </div>
        {view === "bookings" && (
          <>
            <div className="pageTitle">
              <h1>Phiếu đặt phòng</h1>
              <button className="btn primary" onClick={() => setView("rooms")}>
                <Plus />
                Chọn phòng
              </button>
            </div>
            <div className="tableWrap">
              <table>
                <thead>
                  <tr>
                    {[
                      "Mã phiếu",
                      "Người đặt",
                      "Phòng",
                      "Số khách",
                      "Ngày nhận",
                      "Ngày trả",
                      "Ngày lập",
                      "Ghi chú",
                      "Tiền cọc",
                      "Trạng thái",
                      "",
                    ].map((label) => (
                      <th key={label}>{label}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {reservations.map((entry) => (
                    <tr key={entry.id}>
                      <td>#{entry.id}</td>
                      <td>{entry.guest.name}</td>
                      <td>{entry.number}</td>
                      <td>{entry.count}</td>
                      <td>{dateLabel(entry.start)}</td>
                      <td>{dateLabel(entry.end)}</td>
                      <td>{dateLabel(entry.created)}</td>
                      <td className="note">{entry.note || "—"}</td>
                      <td>{money.format(entry.deposit)}</td>
                      <td>{entry.received ? "Đã nhận" : "Chưa nhận phòng"}</td>
                      <td>
                        <button
                          className="link"
                          onClick={() => showBooking(entry)}
                        >
                          Xem phiếu <ChevronRight />
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </main>
      {panel && (
        <Panel
          title={titles[panel.step]}
          room={panel.step === "book" && booking ? null : room}
          close={close}
        >
          {panel.step === "room" && (
            <>
              <div className="flex items-center justify-between">
                <strong>Hôm nay · {dateLabel(today)}</strong>
                <Status status={roomToday} />
              </div>
              <h3>Lịch phòng</h3>
              {details.length === 0 ? (
                <p className="muted">Chưa có lượt đặt hoặc thuê phòng.</p>
              ) : (
                details.map((entry) => (
                  <button
                    key={entry.id}
                    className="record"
                    onClick={() => showBooking(entry)}
                  >
                    <CalendarDays />
                    <span>
                      {entry.guest.name}
                      <small>
                        {dateLabel(entry.start)} –{" "}
                        {entry.end ? dateLabel(entry.end) : "Chưa trả"}
                      </small>
                    </span>
                    <span>{entry.checkedIn ? "Đang thuê" : "Đã đặt"}</span>
                    <ChevronRight />
                  </button>
                ))
              )}
              <footer>
                <button
                  className="btn"
                  onClick={() => setPanel({ ...panel, step: "book" })}
                >
                  <CalendarDays />
                  Đặt phòng
                </button>
                {roomToday === "available" && initial.start === today && (
                  <button
                    className="btn primary"
                    onClick={() => setPanel({ ...panel, step: "checkin" })}
                  >
                    <KeyRound />
                    Nhận phòng
                  </button>
                )}
              </footer>
            </>
          )}
          {panel.step === "book" && (
            <BookingForm {...{ initial, rooms, schedule, save, back }} />
          )}
          {panel.step === "checkin" && (
            <CheckInForm {...{ initial, room, schedule, save, back }} />
          )}
          {panel.step === "detail" && (
            <>
              {booking.checkedIn ? (
                <StayReceipt stay={booking} close={close} />
              ) : (
                <>
                  <strong>
                    {booking.received ? "Đã nhận" : "Chưa nhận phòng"}
                  </strong>
                  <Summary booking={booking} />
                </>
              )}
              {!booking.checkedIn &&
                !booking.received &&
                booking.start >= today && (
                  <footer>
                    <button
                      className="btn"
                      onClick={() => setPanel({ ...panel, step: "book" })}
                    >
                      <Pencil />
                      Sửa phiếu
                    </button>
                    {booking.start === today && (
                      <button
                        className="btn primary"
                        onClick={() => setPanel({ ...panel, step: "checkin" })}
                      >
                        <KeyRound />
                        Nhận phòng
                      </button>
                    )}
                  </footer>
                )}
            </>
          )}
        </Panel>
      )}
    </>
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
  if (failed)
    return (
      <p role="alert" className="p-8 text-center">
        Chưa tải được danh sách phòng.{" "}
        <button className="underline" onClick={() => location.reload()}>
          Thử lại
        </button>
      </p>
    );
  return rooms ? (
    <Desk rooms={rooms} />
  ) : (
    <p className="p-8 text-center">Đang tải phòng…</p>
  );
}

createRoot(document.getElementById("root")).render(<App />);
