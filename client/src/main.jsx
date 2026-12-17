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
import { Access, Profile, request, SignIn } from "./Access";
import { ShieldCheck } from "lucide-react";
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

function Desk({ rooms, user, onSession, change }) {
  const can = (code) => user.permissions.includes(code);
  const showAdmin = can("access") || can("audit");
  const [schedule, setSchedule] = useState(() => sampleSchedule(rooms));
  const [view, setView] = useState(
    can("rooms") ? "rooms" : showAdmin ? "access" : "none",
  );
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
            {can("rooms") && (
              <button
                aria-current={view === "rooms" ? "page" : undefined}
                onClick={() => setView("rooms")}
              >
                <LayoutGrid />
                Sơ đồ phòng
              </button>
            )}
            {can("bookings") && can("rooms") && (
              <button
                aria-current={view === "bookings" ? "page" : undefined}
                onClick={() => setView("bookings")}
              >
                <ClipboardList />
                Phiếu đặt
              </button>
            )}
            {showAdmin && (
              <button
                aria-current={view === "access" ? "page" : undefined}
                onClick={() => setView("access")}
              >
                <ShieldCheck />
                Quản trị
              </button>
            )}
          </nav>
          {!user.demo ? (
            <Profile user={user} onSession={onSession} change={change} />
          ) : (
            <div className="profile">
              <span>LT</span>
              <div>
                Lễ tân<small>Dữ liệu mẫu</small>
              </div>
            </div>
          )}
        </div>
      </header>
      <main className="wrap">
        {view === "access" && showAdmin && (
          <Access
            user={user}
            refresh={async () => onSession(await request("session"))}
          />
        )}
        {view === "none" && (
          <p className="py-8">Vai trò này chưa có màn hình được cấp quyền.</p>
        )}
        {can("rooms") && (
          <div hidden={view !== "rooms"}>
            <Board
              rooms={rooms}
              today={today}
              schedule={schedule}
              openRoom={openRoom}
            />
          </div>
        )}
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
              {!can("bookings") && !can("stays") ? (
                <p className="muted">
                  Vai trò này chỉ được xem tình trạng phòng.
                </p>
              ) : details.length === 0 ? (
                <p className="muted">Chưa có lượt đặt hoặc thuê phòng.</p>
              ) : (
                details
                  .filter((e) => can(e.checkedIn ? "stays" : "bookings"))
                  .map((entry) => (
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
                {can("bookings") && (
                  <button
                    className="btn"
                    onClick={() => setPanel({ ...panel, step: "book" })}
                  >
                    <CalendarDays />
                    Đặt phòng
                  </button>
                )}
                {can("stays") &&
                  roomToday === "available" &&
                  initial.start === today && (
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
                    {can("bookings") && (
                      <button
                        className="btn"
                        onClick={() => setPanel({ ...panel, step: "book" })}
                      >
                        <Pencil />
                        Sửa phiếu
                      </button>
                    )}
                    {can("stays") && booking.start === today && (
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

const demo = { demo: true, permissions: ["rooms", "bookings", "stays"] };
async function loadUser() {
  if (
    import.meta.env.MODE === "mock" ||
    (await request("health")).database === "disabled"
  )
    return demo;
  return request("session");
}

function App() {
  const [user, setUser] = useState(undefined);
  const [rooms, setRooms] = useState([]);
  const [failed, setFailed] = useState(false);
  const [change, setChange] = useState(false);
  function update(next) {
    setChange(false);
    setUser(next);
  }
  useEffect(() => {
    function end() {
      update(null);
    }
    window.addEventListener("session-ended", end);
    loadUser()
      .then(update)
      .catch((e) => {
        if (e.status !== 401) setFailed(true);
      });
    return () => window.removeEventListener("session-ended", end);
  }, []);
  const load = !!user?.permissions.includes("rooms");
  useEffect(() => {
    if (!load) return;
    let active = true;
    request("rooms")
      .then((r) => {
        if (active) setRooms(r);
      })
      .catch((e) => {
        if (active && e.status !== 401) setFailed(true);
      });
    return () => {
      active = false;
    };
  }, [load]);
  if (failed)
    return (
      <p role="alert" className="p-8 text-center">
        Không thể kết nối hệ thống.{" "}
        <button className="underline" onClick={() => location.reload()}>
          Thử lại
        </button>
      </p>
    );
  if (user === undefined || (load && !rooms.length))
    return <p className="p-8 text-center">Đang tải…</p>;
  if (!user || change || user.mustChange || (!user.demo && !user.role))
    return (
      <SignIn
        user={user}
        onSession={update}
        cancel={change ? () => setChange(false) : null}
      />
    );
  return (
    <>
      <Desk
        key={user.role + "-" + user.permissions.join(",")}
        rooms={rooms}
        user={user}
        onSession={update}
        change={() => setChange(true)}
      />
      {!user.demo && load && (
        <p className="muted text-center pb-4 print:hidden">
          Phòng và phiếu đang dùng dữ liệu mẫu. Tài khoản và quyền được lưu trên
          máy chủ.
        </p>
      )}
    </>
  );
}
createRoot(document.getElementById("root")).render(<App />);
